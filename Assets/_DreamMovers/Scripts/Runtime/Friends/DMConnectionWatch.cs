using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Everyone's ping, on the GameState prefab: each player measures their own way to the host and tells it, the host
    /// tells everyone. Also knows when this machine's own connection is bad, and which players have built the map.
    /// </summary>
    public class DMConnectionWatch : NetworkBehaviour
    {
        [SerializeField] DMConnectionSettings settings;

        readonly Dictionary<ulong, ushort> pings = new Dictionary<ulong, ushort>();
        /// <summary>Host: the map build each player has finished.</summary>
        readonly Dictionary<ulong, int> builtMaps = new Dictionary<ulong, int>();
        ulong[] sendIds = Array.Empty<ulong>();
        ushort[] sendPings = Array.Empty<ushort>();
        float nextPing;
        float lastHeardAt;

        public static DMConnectionWatch Instance { get; private set; }

        public DMConnectionSettings Settings => settings;

        public override void OnNetworkSpawn()
        {
            Instance = this;
            lastHeardAt = Time.unscaledTime;
            NetworkManager.OnClientDisconnectCallback += Forget;
        }

        public override void OnNetworkDespawn()
        {
            NetworkManager.OnClientDisconnectCallback -= Forget;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Forget(ulong clientId)
        {
            pings.Remove(clientId);
            builtMaps.Remove(clientId);
        }

        /// <summary>False for the host (no way to go) and until the first measure.</summary>
        public bool TryGetPing(ulong clientId, out int milliseconds)
        {
            bool known = pings.TryGetValue(clientId, out ushort ping);
            milliseconds = ping;
            return known;
        }

        /// <summary>What to tell this player about their connection, null while it is fine.</summary>
        public string Notice
        {
            get
            {
                if (!IsSpawned || IsServer || settings == null || DMRoomFlow.IsChangingScene)
                {
                    return null;
                }
                if (Time.unscaledTime - lastHeardAt > settings.silentSeconds)
                {
                    return DMText.Of(settings.silentText);
                }
                return TryGetPing(NetworkManager.LocalClientId, out int ping) && ping > settings.badPing ? DMText.Of(settings.slowText) : null;
            }
        }

        void Update()
        {
            if (!IsSpawned || settings == null)
            {
                return;
            }
            if (DMRoomFlow.IsChangingScene)
            {
                // Loading keeps the machine busy: silence now says nothing about the connection.
                lastHeardAt = Time.unscaledTime;
            }
            if (Time.unscaledTime < nextPing)
            {
                return;
            }
            nextPing = Time.unscaledTime + settings.pingSeconds;
            if (!IsServer)
            {
                ulong rtt = NetworkManager.NetworkConfig.NetworkTransport.GetCurrentRtt(NetworkManager.ServerClientId);
                ReportPingRpc((ushort)Math.Min(rtt, ushort.MaxValue));
            }
            else if (NetworkManager.ConnectedClientsIds.Count > 1)
            {
                if (sendIds.Length != pings.Count)
                {
                    sendIds = new ulong[pings.Count];
                    sendPings = new ushort[pings.Count];
                }
                pings.Keys.CopyTo(sendIds, 0);
                pings.Values.CopyTo(sendPings, 0);
                PingsRpc(sendIds, sendPings);
            }
        }

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable)]
        void ReportPingRpc(ushort milliseconds, RpcParams rpcParams = default) => pings[rpcParams.Receive.SenderClientId] = milliseconds;

        [Rpc(SendTo.NotServer, Delivery = RpcDelivery.Unreliable)]
        void PingsRpc(ulong[] ids, ushort[] milliseconds)
        {
            lastHeardAt = Time.unscaledTime;
            pings.Clear();
            for (int i = 0; i < ids.Length && i < milliseconds.Length; i++)
            {
                pings[ids[i]] = milliseconds[i];
            }
        }

        // ---- Everyone's map ----

        /// <summary>Client: this machine has built the server's map (or tried and failed, so nobody waits for it).</summary>
        public void ReportMapBuilt(int build)
        {
            if (IsSpawned)
            {
                MapBuiltRpc(build);
            }
        }

        [Rpc(SendTo.Server)]
        void MapBuiltRpc(int build, RpcParams rpcParams = default) => builtMaps[rpcParams.Receive.SenderClientId] = build;

        /// <summary>Host: every other player has this map standing.</summary>
        public bool EveryoneBuilt(int build)
        {
            foreach (ulong clientId in NetworkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.LocalClientId && (!builtMaps.TryGetValue(clientId, out int built) || built != build))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
