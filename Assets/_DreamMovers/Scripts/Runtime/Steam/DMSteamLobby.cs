using System;
using System.Threading.Tasks;
using Steamworks;
using Steamworks.Data;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The Steam lobby that goes with a room played with friends. The host makes one (friends only, or invite only)
    /// once its room is up, so friends can press "Join Game" in their Steam friends list or accept an invite.
    /// A player who joins from Steam gets in the lobby first, reads the host's Steam ID from it, then connects the room.
    /// The room only takes players in its waiting room: the lobby says where the host is ("dm_phase"), and a friend who
    /// joins the lobby during a dream waits there, keeping a seat, until the host is back in the waiting room.
    /// Leaving the room always leaves the lobby too (<see cref="DMSession.Leave"/>), so a refused or dropped player
    /// never keeps a seat. Solo play has no lobby.
    /// </summary>
    public static class DMSteamLobby
    {
        const string HostKey = "dm_host";
        const string VersionKey = "dm_version";
        const string PhaseKey = "dm_phase";
        const string PhaseWaiting = "waiting";
        const string PhasePlaying = "playing";
        const string ConnectLobbyArg = "+connect_lobby";

        static Lobby? current;
        /// <summary>Bumped whenever the room this machine is in ends: a lobby that finishes making too late is dropped.</summary>
        static int roomToken;
        static bool hooked;
        /// <summary>Waiting in the lobby for the host to come back to the waiting room: the host to connect to then.</summary>
        static ulong waitingForHost;
        /// <summary>While waiting: the lobby says the host is back in the waiting room (the menu connects on its next frame).</summary>
        static bool hostIsBack;
        /// <summary>A lobby Steam offered while this machine was in a room: joined only if the player says yes.</summary>
        static ulong askedJoin;
        /// <summary>Host: a lobby member not in the room yet holds a dream back this long at most (one stuck friend must not block it).</summary>
        const float ComingInTimeoutSeconds = 30f;
        static float comingInSince = -1f;
        static int comingInMembers;

        /// <summary>The lobby this machine is in, if any.</summary>
        public static Lobby? Current => current;

        /// <summary>A lobby asked for from Steam (invite, "Join Game", or the game launched by an invite) not joined yet.</summary>
        public static ulong PendingJoin { get; private set; }

        /// <summary>Joining a lobby is under way (between asking Steam and connecting the room).</summary>
        public static bool IsJoining { get; private set; }

        /// <summary>In a friend's Steam lobby during their dream, waiting for them to come back to the waiting room.</summary>
        public static bool IsWaitingForRoom => waitingForHost != 0;

        /// <summary>Friends can be invited to the room this machine is in.</summary>
        public static bool CanInvite => current.HasValue && DMSteam.IsReady;

        /// <summary>Asks the UI to confirm leaving the current room for a friend's (set by Steam, cleared by the UI).</summary>
        public static event Action JoinRequestedWhileInRoom;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            current = null;
            roomToken = 0;
            hooked = false;
            PendingJoin = 0;
            IsJoining = false;
            waitingForHost = 0;
            hostIsBack = false;
            askedJoin = 0;
            comingInSince = -1f;
            comingInMembers = 0;
            JoinRequestedWhileInRoom = null;
        }

        /// <summary>Called by <see cref="DMSteam"/> once Steam is up: listen for invites and "Join Game".</summary>
        internal static void HookSteam()
        {
            if (hooked || !DMSteam.IsReady)
            {
                return;
            }
            hooked = true;
            // Steam's events outlive play mode when domain reload is off: never hook twice.
            SteamFriends.OnGameLobbyJoinRequested -= OnJoinRequested;
            SteamFriends.OnGameLobbyJoinRequested += OnJoinRequested;
            SteamMatchmaking.OnLobbyDataChanged -= OnLobbyDataChanged;
            SteamMatchmaking.OnLobbyDataChanged += OnLobbyDataChanged;
            SteamMatchmaking.OnLobbyMemberLeave -= OnLobbyMemberLeave;
            SteamMatchmaking.OnLobbyMemberLeave += OnLobbyMemberLeave;
            SteamMatchmaking.OnLobbyMemberDisconnected -= OnLobbyMemberLeave;
            SteamMatchmaking.OnLobbyMemberDisconnected += OnLobbyMemberLeave;
            // Steam started the game from an invite: "+connect_lobby <id>" on the command line.
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == ConnectLobbyArg && ulong.TryParse(args[i + 1], out ulong id) && id != 0)
                {
                    AskToJoin(id);
                    break;
                }
            }
        }

        static void OnJoinRequested(Lobby lobby, SteamId friend) => AskToJoin(lobby.Id.Value);

        static void AskToJoin(ulong lobbyId)
        {
            if (current.HasValue && current.Value.Id.Value == lobbyId)
            {
                return;
            }
            if (IsJoining)
            {
                // Already on the way into a friend's room: the player can accept the other invite once there.
                Debug.Log($"[DreamMovers] Steam asked to join lobby {lobbyId} while joining another: ignored");
                return;
            }
            Debug.Log($"[DreamMovers] Steam asked to join lobby {lobbyId}");
            if (DMSession.InRoom)
            {
                // Nothing happens unless the player agrees: a question that goes unanswered (closed, covered, or lost
                // with a scene change) must never pull them into that lobby later.
                askedJoin = lobbyId;
                JoinRequestedWhileInRoom?.Invoke();
                return;
            }
            PendingJoin = lobbyId;
        }

        /// <summary>The player agreed to leave their room for the friend's: joined once back in the menu.</summary>
        public static void AcceptAskedJoin()
        {
            if (askedJoin == 0)
            {
                return;
            }
            PendingJoin = askedJoin;
            askedJoin = 0;
            DMSession.Leave();
        }

        /// <summary>The player chose not to leave their room for the friend's.</summary>
        public static void CancelAskedJoin() => askedJoin = 0;

        /// <summary>
        /// Called every frame from the menu: once out of any room, join the lobby Steam asked for, then connect the room.
        /// </summary>
        public static void TickPendingJoin()
        {
            if (IsWaitingForRoom && hostIsBack && PendingJoin == 0 && !DMSession.InRoom && !DMSession.IsLoadingScene)
            {
                ulong host = waitingForHost;
                waitingForHost = 0;
                hostIsBack = false;
                Debug.Log("[DreamMovers] friends are back in the waiting room: joining");
                DMSession.JoinFriend(host);
                return;
            }
            if (PendingJoin == 0 || IsJoining || DMSession.InRoom || DMSession.IsLoadingScene || !DMSteam.IsReady)
            {
                return;
            }
            if (IsWaitingForRoom)
            {
                // Another invite while waiting for the first friend: go with the newer one.
                LeaveRoom();
            }
            ulong id = PendingJoin;
            PendingJoin = 0;
            _ = JoinAsync(id);
        }

        static async Task JoinAsync(ulong lobbyId)
        {
            IsJoining = true;
            DMJoinRetry.Remember(() => PendingJoin = lobbyId);
            try
            {
                var lobby = new Lobby(lobbyId);
                RoomEnter result = await lobby.Join();
                Debug.Log($"[DreamMovers] Steam lobby {lobbyId} join: {result}");
                if (result != RoomEnter.Success)
                {
                    DMSession.ShowMenuMessage(result == RoomEnter.Full ? DMConnectionMessages.FriendRoomFull : DMConnectionMessages.FriendRoomNotOpen);
                    return;
                }
                string version = lobby.GetData(VersionKey);
                if (version != Application.version)
                {
                    lobby.Leave();
                    DMSession.ShowMenuMessage(DMConnectionMessages.OtherVersion(version, Application.version));
                    return;
                }
                ulong host = ulong.TryParse(lobby.GetData(HostKey), out ulong parsed) ? parsed : lobby.Owner.Id.Value;
                if (host == DMSteam.MySteamId)
                {
                    // Same Steam account on two copies of the game: Steam cannot connect an account to itself.
                    lobby.Leave();
                    DMSession.ShowMenuMessage(DMConnectionMessages.SameSteamAccount);
                    return;
                }
                current = lobby;
                roomToken++;
                if (lobby.GetData(PhaseKey) == PhasePlaying)
                {
                    // The friends are in a dream: keep the seat in the lobby and go in when they are back.
                    waitingForHost = host;
                    hostIsBack = false;
                    Debug.Log($"[DreamMovers] friends are in a dream: waiting in Steam lobby {lobbyId}");
                    return;
                }
                DMSession.JoinFriend(host);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[DreamMovers] joining Steam lobby {lobbyId} failed: {e.Message}");
                DMSession.ShowMenuMessage(DMConnectionMessages.FriendRoomFailed);
            }
            finally
            {
                IsJoining = false;
            }
        }

        /// <summary>Host: the room is up over Steam; make its lobby. A room left before Steam answers drops the lobby.</summary>
        public static async void CreateForRoom(int maxPlayers, bool inviteOnly)
        {
            int token = ++roomToken;
            Lobby? made = null;
            try
            {
                made = await SteamMatchmaking.CreateLobbyAsync(maxPlayers);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[DreamMovers] creating the Steam lobby failed: {e.Message}");
            }
            if (token != roomToken)
            {
                made?.Leave();
                return;
            }
            if (!made.HasValue)
            {
                DMSession.Leave(DMConnectionMessages.LobbyFailed);
                return;
            }
            Lobby lobby = made.Value;
            if (inviteOnly)
            {
                lobby.SetPrivate();
            }
            else
            {
                lobby.SetFriendsOnly();
            }
            lobby.SetJoinable(true);
            lobby.SetData(HostKey, DMSteam.MySteamId.ToString());
            lobby.SetData(VersionKey, Application.version);
            lobby.SetData(PhaseKey, DMRoomFlow.InWaitingRoom ? PhaseWaiting : PhasePlaying);
            current = lobby;
            Debug.Log($"[DreamMovers] Steam lobby {lobby.Id.Value} ready ({(inviteOnly ? "invite only" : "friends only")}, {maxPlayers} players)");
        }

        /// <summary>Host: the Steam account is in this room's lobby (the only way friends get in).</summary>
        public static bool IsMember(ulong steamId)
        {
            if (!current.HasValue || !DMSteam.IsReady || steamId == 0)
            {
                return false;
            }
            foreach (Friend member in current.Value.Members)
            {
                if (member.Id.Value == steamId)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Host: tell the lobby whether the room takes players now, so friends know whether to come in or wait.</summary>
        public static void SetPhase(bool open)
        {
            if (current.HasValue && DMSteam.IsReady && current.Value.IsOwnedBy(SteamClient.SteamId))
            {
                current.Value.SetData(PhaseKey, open ? PhaseWaiting : PhasePlaying);
            }
        }

        /// <summary>
        /// Host, in the waiting room: someone is in the Steam lobby but not in the room yet (connecting through the relay,
        /// or coming back from waiting out a dream). A dream should not start under them; after
        /// <see cref="ComingInTimeoutSeconds"/> without anyone new arriving the room stops waiting.
        /// </summary>
        public static bool HasMembersComingIn(int playersInRoom)
        {
            if (!DMRoomFlow.InWaitingRoom || !current.HasValue || !DMSteam.IsReady || !current.Value.IsOwnedBy(SteamClient.SteamId))
            {
                comingInSince = -1f;
                return false;
            }
            int members = current.Value.MemberCount;
            if (members <= playersInRoom)
            {
                comingInSince = -1f;
                return false;
            }
            if (comingInSince < 0f || members != comingInMembers)
            {
                comingInSince = Time.realtimeSinceStartup;
                comingInMembers = members;
            }
            return Time.realtimeSinceStartup - comingInSince < ComingInTimeoutSeconds;
        }

        /// <summary>
        /// Player: the host refused us because a dream had started meanwhile. Keep the lobby seat and wait for the
        /// waiting room again instead of leaving. False when there is no lobby to wait in.
        /// </summary>
        /// <param name="dropped">The connection broke instead: go straight back in if the host is in the waiting room.</param>
        public static bool WaitAgainFor(ulong host, bool dropped = false)
        {
            if (!current.HasValue || host == 0 || !DMSteam.IsReady)
            {
                return false;
            }
            waitingForHost = host;
            // Only a change of the lobby's data says the host is back: what it reads now may be from before the dream.
            hostIsBack = dropped && current.Value.GetData(PhaseKey) != PhasePlaying;
            Debug.Log($"[DreamMovers] {(dropped ? "dropped out" : "a dream started first")}: waiting in the Steam lobby");
            return true;
        }

        static void OnLobbyDataChanged(Lobby lobby)
        {
            if (!IsWaitingForRoom || !current.HasValue || current.Value.Id != lobby.Id)
            {
                return;
            }
            hostIsBack = lobby.GetData(PhaseKey) != PhasePlaying;
        }

        static void OnLobbyMemberLeave(Lobby lobby, Friend member)
        {
            if (IsWaitingForRoom && current.HasValue && current.Value.Id == lobby.Id && member.Id.Value == waitingForHost)
            {
                // Only while waiting: once in the room, the room itself says when the host closes it.
                LeaveRoom();
                DMSession.ShowMenuMessage(DMConnectionMessages.HostClosedRoom);
            }
        }

        /// <summary>Open Steam's invite window for the current lobby.</summary>
        public static void OpenInvite()
        {
            if (CanInvite)
            {
                SteamFriends.OpenGameInviteOverlay(current.Value.Id);
            }
        }

        /// <summary>Open the Steam friends list, where a friend's "Join Game" lives.</summary>
        public static void OpenFriends()
        {
            if (DMSteam.IsReady)
            {
                SteamFriends.OpenOverlay("friends");
            }
        }

        /// <summary>The room ended for this machine: leave its lobby (a lobby still being made is dropped when it arrives).</summary>
        public static void LeaveRoom()
        {
            roomToken++;
            waitingForHost = 0;
            hostIsBack = false;
            if (current.HasValue)
            {
                current.Value.Leave();
                current = null;
            }
        }
    }
}
