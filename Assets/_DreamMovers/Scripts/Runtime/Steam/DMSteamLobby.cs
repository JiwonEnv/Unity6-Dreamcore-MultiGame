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
    /// Leaving the room always leaves the lobby too (<see cref="DMSession.Leave"/>), so a refused or dropped player
    /// never keeps a seat. Solo play has no lobby.
    /// </summary>
    public static class DMSteamLobby
    {
        const string HostKey = "dm_host";
        const string VersionKey = "dm_version";
        const string ConnectLobbyArg = "+connect_lobby";

        static Lobby? current;
        /// <summary>Bumped whenever the room this machine is in ends: a lobby that finishes making too late is dropped.</summary>
        static int roomToken;
        static bool hooked;

        /// <summary>The lobby this machine is in, if any.</summary>
        public static Lobby? Current => current;

        /// <summary>A lobby asked for from Steam (invite, "Join Game", or the game launched by an invite) not joined yet.</summary>
        public static ulong PendingJoin { get; private set; }

        /// <summary>Joining a lobby is under way (between asking Steam and connecting the room).</summary>
        public static bool IsJoining { get; private set; }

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
            PendingJoin = lobbyId;
            Debug.Log($"[DreamMovers] Steam asked to join lobby {lobbyId}");
            if (DMSession.InRoom)
            {
                JoinRequestedWhileInRoom?.Invoke();
            }
        }

        /// <summary>The player chose not to leave their room for the friend's.</summary>
        public static void CancelPendingJoin() => PendingJoin = 0;

        /// <summary>
        /// Called every frame from the menu: once out of any room, join the lobby Steam asked for, then connect the room.
        /// </summary>
        public static void TickPendingJoin()
        {
            if (PendingJoin == 0 || IsJoining || DMSession.InRoom || DMSession.IsLoadingScene || !DMSteam.IsReady)
            {
                return;
            }
            ulong id = PendingJoin;
            PendingJoin = 0;
            _ = JoinAsync(id);
        }

        static async Task JoinAsync(ulong lobbyId)
        {
            IsJoining = true;
            try
            {
                var lobby = new Lobby(lobbyId);
                RoomEnter result = await lobby.Join();
                Debug.Log($"[DreamMovers] Steam lobby {lobbyId} join: {result}");
                if (result != RoomEnter.Success)
                {
                    DMSession.ShowMenuMessage(result == RoomEnter.Full ? "친구의 방이 가득 찼습니다" : "친구의 방에 들어가지 못했습니다. 방이 닫혔거나 판이 진행 중일 수 있습니다");
                    return;
                }
                string version = lobby.GetData(VersionKey);
                if (version != Application.version)
                {
                    lobby.Leave();
                    DMSession.ShowMenuMessage($"게임 버전이 다릅니다 (방: {(string.IsNullOrEmpty(version) ? "알 수 없음" : version)}, 나: {Application.version})");
                    return;
                }
                ulong host = ulong.TryParse(lobby.GetData(HostKey), out ulong parsed) ? parsed : lobby.Owner.Id.Value;
                if (host == DMSteam.MySteamId)
                {
                    // Same Steam account on two copies of the game: Steam cannot connect an account to itself.
                    lobby.Leave();
                    DMSession.ShowMenuMessage("같은 Steam 계정의 방에는 참가할 수 없습니다. 다른 계정으로 접속해 주세요");
                    return;
                }
                current = lobby;
                roomToken++;
                DMSession.JoinFriend(host);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[DreamMovers] joining Steam lobby {lobbyId} failed: {e.Message}");
                DMSession.ShowMenuMessage("친구의 방에 들어가지 못했습니다");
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
                DMSession.Leave("Steam 로비를 만들지 못했습니다. Steam 연결을 확인해 주세요");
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
            current = lobby;
            Debug.Log($"[DreamMovers] Steam lobby {lobby.Id.Value} ready ({(inviteOnly ? "invite only" : "friends only")}, {maxPlayers} players)");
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
            if (current.HasValue)
            {
                current.Value.Leave();
                current = null;
            }
        }
    }
}
