// Based on the Facepunch Transport for Netcode for GameObjects (MIT License)
// by Nico Thomas and Floris van Onna, from Unity-Technologies/multiplayer-community-contributions.
// Changed for Dream Movers:
// - Steam itself is started and closed by DMSteam, not by the transport, so leaving a room no longer shuts Steam down
//   (lobbies and invites keep working in the menu).
// - Starting fails cleanly when Steam is not running, and shutting down forgets the old connections.
// - Ping comes from Steam instead of always 0; messages are copied without unsafe code; reliable messages skip Nagle
//   because Netcode already batches them each tick.
// - Connections close with linger, so the last message (why a player was refused or the room closed) still arrives,
//   and the host's listen socket closes a few seconds later instead of cutting those connections off.
// - Connections that drop are closed, as Steam asks, so their handles are freed.
// - Only members of the room's Steam lobby may connect: the lobby is where "friends only" / "invite only" is enforced,
//   and anyone who knows the host's Steam ID could otherwise knock on the relay socket directly.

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

        /// <summary>How long a closed room's listen socket stays open so its lingering connections can finish sending.</summary>
        const float SocketCloseDelaySeconds = 3f;
        /// <summary>Listen sockets of rooms that just closed, and when to close them (ticked by <see cref="DMSteam"/>).</summary>
        static readonly List<(SocketManager socket, float closeAt)> ClosingSockets = new List<(SocketManager, float)>();

        static LogLevel Level => NetworkManager.Singleton != null ? NetworkManager.Singleton.LogLevel : LogLevel.Normal;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => ClosingSockets.Clear();

        /// <summary>Close the listen sockets whose time is up (all of them when <paramref name="now"/> is true).</summary>
        internal static void CloseOldSockets(bool now)
        {
            for (int i = ClosingSockets.Count - 1; i >= 0; i--)
            {
                if (!now && Time.realtimeSinceStartup < ClosingSockets[i].closeAt)
                {
                    continue;
                }
                try
                {
                    ClosingSockets[i].socket.Close();
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[{nameof(DMSteamTransport)}] closing an old relay socket failed: {e.Message}");
                }
                ClosingSockets.RemoveAt(i);
            }
        }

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
            // A room closed seconds ago may still hold the relay port: let it go first.
            CloseOldSockets(true);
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
            connectionManager?.Connection.Close(true);
        }

        public override void DisconnectRemoteClient(ulong clientId)
        {
            if (clients.TryGetValue(clientId, out Client client))
            {
                // Linger: Steam keeps sending what is queued (the reason for the kick) before it closes.
                client.Connection.Flush();
                client.Connection.Close(true);
                clients.Remove(clientId);
            }
        }

        public override void Shutdown()
        {
            try
            {
                connectionManager?.Close();
                if (socketManager != null)
                {
                    foreach (Client client in clients.Values)
                    {
                        client.Connection.Flush();
                        client.Connection.Close(true);
                    }
                    // Closing the listen socket now would cut the lingering connections off: close it a little later.
                    ClosingSockets.Add((socketManager, Time.realtimeSinceStartup + SocketCloseDelaySeconds));
                }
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
            ulong caller = info.Identity.SteamId.Value;
            if (!DMSteamLobby.IsMember(caller) && !DMArgs.Has("dmsteam"))
            {
                // Not in the room's lobby (a friend always joins it first): refused before Netcode even hears of it.
                // -dmsteam dev runs connect by Steam ID without a lobby.
                Debug.Log($"[{nameof(DMSteamTransport)}] refused {caller}: not in the room's lobby");
                connection.Close();
                return;
            }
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
            // Steam asks for every dropped connection to be closed, or its handle is never freed.
            connection.Close();
            if (clients.Remove(connection.Id))
            {
                InvokeOnTransportEvent(NetworkEvent.Disconnect, connection.Id, default, Time.realtimeSinceStartup);
            }
        }

        void ISocketManager.OnMessage(Connection connection, NetIdentity identity, IntPtr data, int size, long messageNum, long recvTime, int channel)
        {
            InvokeOnTransportEvent(NetworkEvent.Data, connection.Id, Copy(data, size), Time.realtimeSinceStartup);
        }

        /// <summary>Host: this Steam account has a connection to us (Steam itself vouches for who it is).</summary>
        public bool IsConnectedAccount(ulong steamId)
        {
            foreach (Client client in clients.Values)
            {
                if (client.SteamId.Value == steamId)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
