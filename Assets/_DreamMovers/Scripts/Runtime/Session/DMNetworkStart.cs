using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Starts the network for what <see cref="DMSession"/> was asked: over Steam (<see cref="DMSteamTransport"/>) or by IP
    /// address (<see cref="UnityTransport"/>). False when it would not start.
    /// </summary>
    public static class DMNetworkStart
    {
        /// <summary>By IP address on <see cref="DMSession.Port"/>: playing alone, development and tests.</summary>
        public static bool OverAddress(NetworkManager net, DMSessionRole role)
        {
            var transport = net.GetComponent<UnityTransport>();
            net.NetworkConfig.NetworkTransport = transport;
            if (role == DMSessionRole.Host)
            {
                // Alone: listen on this PC only, so nobody on the network can even knock, and on any free port
                // (port 0: the system picks one), so another program on the usual port cannot stop a solo game.
                transport.SetConnectionData("127.0.0.1", DMSession.IsSolo ? (ushort)0 : DMSession.Port, DMSession.IsSolo ? "127.0.0.1" : "0.0.0.0");
                return net.StartHost();
            }
            transport.SetConnectionData(DMSession.Address, DMSession.Port);
            transport.ConnectTimeoutMS = 1000;
            transport.MaxConnectAttempts = Mathf.CeilToInt(DMSession.ConnectTimeoutSeconds);
            return net.StartClient();
        }

        /// <summary>Over Steam's relay, to the host's Steam ID.</summary>
        public static bool OverSteam(NetworkManager net, DMSessionRole role)
        {
            // Added here rather than in the scene: the network object is rebuilt with every game scene anyway.
            var transport = net.GetComponent<DMSteamTransport>();
            if (transport == null)
            {
                transport = net.gameObject.AddComponent<DMSteamTransport>();
            }
            net.NetworkConfig.NetworkTransport = transport;
            if (role == DMSessionRole.Host)
            {
                bool hosted = net.StartHost();
                if (hosted)
                {
                    Debug.Log($"[DreamMovers] hosting over Steam as {DMSteam.MySteamId}");
                    DMSteamLobby.CreateForRoom(DMSession.MaxPlayers, DMSession.InviteOnly);
                }
                return hosted;
            }
            transport.TargetSteamId = DMSession.SteamHost;
            return net.StartClient();
        }
    }
}
