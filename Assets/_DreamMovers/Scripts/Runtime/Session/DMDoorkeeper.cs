using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The host at the door: answers every player who knocks (same game version, room not full, not sent away before, and no
    /// joining while a round runs unless the room allows it), knows who is still on the way in, and sends players away.
    /// </summary>
    public static class DMDoorkeeper
    {
        /// <summary>Host: who dropped out and who was sent away, for as long as the room is open.</summary>
        public static readonly DMRoomMemory Memory = new DMRoomMemory();
        /// <summary>Host: someone let in who still has not arrived after this long is dropped (they would hold back every dream).</summary>
        const float ApprovedTimeoutSeconds = DMSession.SyncTimeoutSeconds + 15f;

        /// <summary>
        /// Host: someone is still coming in (a dream must not start under them): knocking, let in but not connected, or
        /// in the room's Steam lobby but not in the room yet.
        /// </summary>
        public static bool HasPendingJoins
        {
            get
            {
                if (DMRoomPlayers.Arriving.Count > 0)
                {
                    return true;
                }
                NetworkManager net = NetworkManager.Singleton;
                if (net == null || !net.IsServer)
                {
                    return false;
                }
                return net.PendingClients.Count > 0 || DMSteamLobby.HasMembersComingIn(net.ConnectedClientsIds.Count);
            }
        }

        /// <summary>Host: the answer to a knock.</summary>
        public static void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            NetworkManager net = NetworkManager.Singleton;
            DMJoinRequest join = DMJoinRequest.Read(request.Payload);
            bool isHost = net != null && request.ClientNetworkId == NetworkManager.ServerClientId;
            // Players let in on an earlier knock this frame are not in the connected list yet.
            int inRoom = net != null ? net.ConnectedClientsIds.Count + DMRoomPlayers.Arriving.Keys.Count(id => !net.ConnectedClientsIds.Contains(id)) : 0;
            // Players come in only while the host sits in the waiting room (not in a dream, not mid scene change).
            bool roundRunning = !DMRoomFlow.InWaitingRoom;
            string reason = string.Empty;
            bool approved;
            if (DMSession.IsClosing)
            {
                // Knocked in the seconds the host spends telling everyone the room is closing.
                approved = false;
                reason = DMConnectionMessages.RoomClosing;
            }
            else
            {
                string person = DMRoomMemory.KeyFor(join.SteamId, join.Nickname);
                // Mid-dream only while it is really running, and not for someone who dropped out of this very one.
                bool duringRound = DMSession.AllowJoinDuringRound && !DMRoomFlow.IsChangingScene && !Memory.MustWait(person)
                    && DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing;
                approved = isHost || (IsWelcome(net, join, person, out reason)
                    && DMJoinRules.Evaluate(join, Application.version, inRoom, DMSession.MaxPlayers, roundRunning, duringRound, out reason));
            }
            response.Approved = approved;
            response.Reason = approved ? string.Empty : reason;
            // Dolls are spawned by the game mode, not as automatic player objects.
            response.CreatePlayerObject = false;
            response.Pending = false;
            if (approved)
            {
                if (!isHost)
                {
                    DMRoomPlayers.Arriving[request.ClientNetworkId] = Time.unscaledTime;
                }
                DMRoomPlayers.Add(request.ClientNetworkId, join);
            }
        }

        /// <summary>Not sent away before, and really the Steam account they say they are.</summary>
        static bool IsWelcome(NetworkManager net, DMJoinRequest join, string person, out string reason)
        {
            reason = string.Empty;
            if (Memory.IsKicked(person))
            {
                reason = DMConnectionMessages.Kicked;
                return false;
            }
            var steam = net != null ? net.NetworkConfig.NetworkTransport as DMSteamTransport : null;
            if (steam != null && (!steam.IsConnectedAccount(join.SteamId) || DMRoomPlayers.HasAccount(join.SteamId)))
            {
                reason = DMConnectionMessages.SteamAccountUnknown;
                return false;
            }
            return true;
        }

        /// <summary>Host: send a player away. They cannot come back while this room is open.</summary>
        public static bool Kick(ulong clientId)
        {
            NetworkManager net = NetworkManager.Singleton;
            if (net == null || !net.IsServer || clientId == NetworkManager.ServerClientId || !net.ConnectedClientsIds.Contains(clientId))
            {
                return false;
            }
            Memory.Kick(DMRoomMemory.KeyFor(DMRoomPlayers.SteamIdFor(clientId), DMRoomPlayers.NameFor(clientId)));
            Debug.Log($"[DreamMovers] client {clientId} was sent away");
            net.DisconnectClient(clientId, DMConnectionMessages.Kicked);
            return true;
        }

        /// <summary>Host: someone let in long ago who still has not finished coming in is dropped, so dreams can start.</summary>
        public static void DropWhoNeverArrived()
        {
            NetworkManager net = NetworkManager.Singleton;
            if (net == null || !net.IsServer || DMRoomPlayers.Arriving.Count == 0)
            {
                return;
            }
            foreach (KeyValuePair<ulong, float> entry in DMRoomPlayers.Arriving.ToList())
            {
                if (Time.unscaledTime - entry.Value > ApprovedTimeoutSeconds)
                {
                    DMRoomPlayers.Arriving.Remove(entry.Key);
                    Debug.Log($"[DreamMovers] client {entry.Key} was let in {ApprovedTimeoutSeconds:0} s ago and never arrived: dropped");
                    net.DisconnectClient(entry.Key, DMConnectionMessages.TooSlowForHost);
                }
            }
        }
    }
}
