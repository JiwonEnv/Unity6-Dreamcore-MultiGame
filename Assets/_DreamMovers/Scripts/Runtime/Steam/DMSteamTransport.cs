// Based on the Facepunch Transport for Netcode for GameObjects (MIT License)
// by Nico Thomas and Floris van Onna, from Unity-Technologies/multiplayer-community-contributions.
// Changed for Dream Movers:
// - Steam itself is started and closed by DMSteam, not by the transport, so leaving a room no longer shuts Steam down
//   (lobbies and invites keep working in the menu).
// - Starting fails cleanly when Steam is not running, and shutting down forgets the old connections.
// - Ping comes from Steam instead of always 0; messages are copied without unsafe code; reliable messages skip Nagle
//   because Netcode already batches them each tick.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Steamworks;
using Steamworks.Data;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Netcode transport over Steam's relay network: the host opens a relay socket, players connect to the host's
    /// Steam ID. No IP address is ever shown or needed, and no port has to be opened.
    /// </summary>
    public class DMSteamTransport : NetworkTransport, IConnectionManager, ISocketManager
    {
        class Client
        {
            public SteamId SteamId;
            public Connection Connection;
        }

        /// <summary>Client: the host to connect to.</summary>
        public ulong TargetSteamId { get; set; }

        ConnectionManager connectionManager;
        SocketManager socketManager;
        readonly Dictionary<ulong, Client> clients = new Dictionary<ulong, Client>();
        byte[] payloadCache = new byte[4096];

        static LogLevel Level => NetworkManager.Singleton != null ? NetworkManager.Singleton.LogLevel : LogLevel.Normal;

        public override ulong ServerClientId => 0;

        public override void Initialize(NetworkManager networkManager = null)
        {
            clients.Clear();
        }

        public override bool StartServer()
        {
            if (!DMSteam.IsReady)
            {
                return false;
            }
            try
            {
                socketManager = SteamNetworkingSockets.CreateRelaySocket<SocketManager>();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[{nameof(DMSteamTransport)}] could not open the relay socket: {e.Message}");
                socketManager = null;
                return false;
            }
            socketManager.Interface = this;
            return true;
        }

        public override bool StartClient()
        {
            if (!DMSteam.IsReady || TargetSteamId == 0)
            {
                return false;
            }
            try
            {
                connectionManager = SteamNetworkingSockets.ConnectRelay<ConnectionManager>(TargetSteamId);
            }
            catch (Exception e)
            {
                // Steam refuses some targets outright (for one, this machine's own account).
                Debug.LogWarning($"[{nameof(DMSteamTransport)}] could not connect to {TargetSteamId}: {e.Message}");
                connectionManager = null;
                return false;
            }
            connectionManager.Interface = this;
            return true;
        }

        public override void Send(ulong clientId, ArraySegment<byte> data, NetworkDelivery delivery)
        {
            SendType sendType = delivery == NetworkDelivery.Unreliable || delivery == NetworkDelivery.UnreliableSequenced
                ? SendType.Unreliable
                : SendType.Reliable | SendType.NoNagle;
            if (clientId == ServerClientId)
            {
                connectionManager?.Connection.SendMessage(data.Array, data.Offset, data.Count, sendType);
            }
            else if (clients.TryGetValue(clientId, out Client client))
            {
                client.Connection.SendMessage(data.Array, data.Offset, data.Count, sendType);
            }
            else if (Level <= LogLevel.Normal)
            {
                Debug.LogWarning($"[{nameof(DMSteamTransport)}] no player {clientId} to send to");
            }
        }

        public override NetworkEvent PollEvent(out ulong clientId, out ArraySegment<byte> payload, out float receiveTime)
        {
            // Receiving raises the events below (InvokeOnTransportEvent) right away; nothing is left to poll.
            connectionManager?.Receive();
            socketManager?.Receive();
            clientId = 0;
            receiveTime = Time.realtimeSinceStartup;
            payload = default;
            return NetworkEvent.Nothing;
        }

        public override ulong GetCurrentRtt(ulong clientId)
        {
            if (clientId == ServerClientId && connectionManager != null)
            {
                return (ulong)Mathf.Max(0, connectionManager.Connection.QuickStatus().Ping);
            }
            return clients.TryGetValue(clientId, out Client client) ? (ulong)Mathf.Max(0, client.Connection.QuickStatus().Ping) : 0;
        }

        public override void DisconnectLocalClient()
        {
            connectionManager?.Connection.Close();
        }

        public override void DisconnectRemoteClient(ulong clientId)
        {
            if (clients.TryGetValue(clientId, out Client client))
            {
                // Send what is queued (the reason for the kick) before closing.
                client.Connection.Flush();
                client.Connection.Close();
                clients.Remove(clientId);
            }
        }

        public override void Shutdown()
        {
            try
            {
                connectionManager?.Close();
                socketManager?.Close();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[{nameof(DMSteamTransport)}] closing the Steam connection failed: {e.Message}");
            }
            connectionManager = null;
            socketManager = null;
            clients.Clear();
        }

        ArraySegment<byte> Copy(IntPtr data, int size)
        {
            if (payloadCache.Length < size)
            {
                payloadCache = new byte[Math.Max(payloadCache.Length * 2, size)];
            }
            Marshal.Copy(data, payloadCache, 0, size);
            return new ArraySegment<byte>(payloadCache, 0, size);
        }

        // ---- Client side: our connection to the host ----

        void IConnectionManager.OnConnecting(ConnectionInfo info)
        {
        }

        void IConnectionManager.OnConnected(ConnectionInfo info)
        {
            InvokeOnTransportEvent(NetworkEvent.Connect, ServerClientId, default, Time.realtimeSinceStartup);
        }

        void IConnectionManager.OnDisconnected(ConnectionInfo info)
        {
            InvokeOnTransportEvent(NetworkEvent.Disconnect, ServerClientId, default, Time.realtimeSinceStartup);
        }

        void IConnectionManager.OnMessage(IntPtr data, int size, long messageNum, long recvTime, int channel)
        {
            InvokeOnTransportEvent(NetworkEvent.Data, ServerClientId, Copy(data, size), Time.realtimeSinceStartup);
        }

        // ---- Host side: players connected to our relay socket ----

        void ISocketManager.OnConnecting(Connection connection, ConnectionInfo info)
        {
            // Netcode's connection approval decides who stays (version, room size, round state).
            connection.Accept();
        }

        void ISocketManager.OnConnected(Connection connection, ConnectionInfo info)
        {
            if (clients.ContainsKey(connection.Id))
            {
                return;
            }
            clients.Add(connection.Id, new Client { Connection = connection, SteamId = info.Identity.SteamId });
            InvokeOnTransportEvent(NetworkEvent.Connect, connection.Id, default, Time.realtimeSinceStartup);
        }

        void ISocketManager.OnDisconnected(Connection connection, ConnectionInfo info)
        {
            if (clients.Remove(connection.Id))
            {
                InvokeOnTransportEvent(NetworkEvent.Disconnect, connection.Id, default, Time.realtimeSinceStartup);
            }
        }

        void ISocketManager.OnMessage(Connection connection, NetIdentity identity, IntPtr data, int size, long messageNum, long recvTime, int channel)
        {
            InvokeOnTransportEvent(NetworkEvent.Data, connection.Id, Copy(data, size), Time.realtimeSinceStartup);
        }

        /// <summary>Host: the Steam account behind a Netcode client id (0 when unknown).</summary>
        public ulong SteamIdFor(ulong clientId) => clients.TryGetValue(clientId, out Client client) ? client.SteamId.Value : 0;
    }
}
