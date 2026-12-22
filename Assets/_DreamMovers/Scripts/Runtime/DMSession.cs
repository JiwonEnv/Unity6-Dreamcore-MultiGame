using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamMovers
{
    /// <summary>
    /// Getting into a room and out of it: the menu asks to host or join, the game scene loads, the network starts, and
    /// leaving (or being dropped) shuts it down and goes back to the menu with the reason.
    /// The host checks every player who knocks: same game version, room not full, and (if turned off) no joining
    /// while a round runs. Players connect over Steam's relay to the host's Steam ID (<see cref="DMSteamTransport"/>),
    /// or by IP address on port 7777 for development and tests (<see cref="UnityTransport"/>).
    /// </summary>
    public static class DMSession
    {
        public const string MenuScene = "MainMenu";
        /// <summary>The dream (the generated map).</summary>
        public const string GameScene = "ProcGen";
        /// <summary>Where every room starts and comes back to between dreams.</summary>
        public const string RoomScene = DMRoomFlow.WaitingRoomScene;
        public const ushort Port = 7777;
        public const int MaxRoomSize = 4;
        /// <summary>A player who has not connected after this long gives up (the transport alone would try for a minute).</summary>
        public const float MenuConnectTimeoutSeconds = 12f;
        /// <summary>-dmclient runs start next to a host that may still be loading: wait as long as the transport would.</summary>
        public const float CommandLineConnectTimeoutSeconds = 60f;
        /// <summary>Longest a closing host waits for its players to receive "the room was closed".</summary>
        const float CloseRoomTimeoutSeconds = 6f;
        const string HostClosedRoom = "방장이 방을 닫았습니다";
        /// <summary>The host's refusal while a dream runs (a Steam player who hears it goes back to waiting in the lobby).</summary>
        public const string RoundRunningRefusal = "판이 진행 중이라 지금은 들어갈 수 없습니다. 판이 끝나고 대기실로 돌아오면 다시 참가해 주세요";

        public const string KickedReason = "방장이 방에서 내보냈습니다";

        static readonly Dictionary<ulong, string> Names = new Dictionary<ulong, string>();
        static readonly Dictionary<ulong, DMLook> Looks = new Dictionary<ulong, DMLook>();
        /// <summary>Server: the Steam account behind each player (rooms over Steam only).</summary>
        static readonly Dictionary<ulong, ulong> Accounts = new Dictionary<ulong, ulong>();
        /// <summary>Host: who dropped out and who was sent away, for as long as the room is open.</summary>
        public static readonly DMRoomMemory Memory = new DMRoomMemory();
        /// <summary>Server: let in but not connected yet (Netcode adds them a frame later), so they count toward the room size.</summary>
        static readonly Dictionary<ulong, float> Approved = new Dictionary<ulong, float>();
        /// <summary>
        /// Once let in, a player has this long to load the room and sync before giving up (client) — loading a slow
        /// PC's waiting room is not counted in the connect timeout.
        /// </summary>
        public const float SyncTimeoutSeconds = 60f;
        /// <summary>Host: someone let in who still has not arrived after this long is dropped (they would hold back every dream).</summary>
        const float ApprovedTimeoutSeconds = SyncTimeoutSeconds + 15f;
        /// <summary>Client: when the host let this player in (0 = not yet).</summary>
        static float approvedAt;
        static NetworkManager hooked;
        static AsyncOperation sceneLoad;
        static float connectStartedAt;
        static bool leaving;
        static bool closing;
        static Runner runner;

        /// <summary>What the menu asked for and the game scene has not started yet.</summary>
        public static DMSessionRole Pending { get; private set; }
        public static DMSessionRole Role { get; private set; }
        public static string Address { get; private set; } = "127.0.0.1";
        /// <summary>How the next room connects: Steam relay or IP address (dev and tests).</summary>
        public static DMConnection Connection { get; private set; } = DMConnection.Address;
        /// <summary>Client over Steam: the host's Steam ID.</summary>
        public static ulong SteamHost { get; private set; }
        /// <summary>What the menus may show about the host being joined: the IP in dev runs, nothing private over Steam.</summary>
        public static string HostLabel => Connection == DMConnection.Steam ? "Steam" : Address;
        public static int MaxPlayers { get; private set; } = MaxRoomSize;
        /// <summary>Only invited friends may join (otherwise any Steam friend can press "Join Game").</summary>
        public static bool InviteOnly { get; private set; }
        /// <summary>Playing alone: the room listens on this PC only and takes nobody else.</summary>
        public static bool IsSolo { get; private set; }
        /// <summary>A Steam join waits this long for the host (the relay can take a few seconds to set up).</summary>
        public const float SteamConnectTimeoutSeconds = 20f;
        /// <summary>The room also takes players outside the waiting room (during a dream). Off (the rule): waiting room only.</summary>
        public static bool AllowJoinDuringRound { get; set; }
        /// <summary>This client got into the room at least once (decides what a drop means).</summary>
        public static bool WasConnected { get; private set; }
        /// <summary>A message for the menu to show once (why we left the room).</summary>
        public static string MenuMessage { get; set; }
        /// <summary>Why this machine last left a room (kept after the menu has shown it; checks and logs).</summary>
        public static string LastLeaveReason { get; private set; }
        /// <summary>How long this join waits for the host.</summary>
        public static float ConnectTimeoutSeconds { get; private set; } = MenuConnectTimeoutSeconds;
        /// <summary>The host is telling its players the room is closing (then goes back to the menu).</summary>
        public static bool IsClosing => closing;

        public static bool IsLoadingScene => sceneLoad != null && !sceneLoad.isDone;

        /// <summary>Static state survives entering play mode again when domain reload is off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ForgetPlayers();
            Memory.Clear();
            approvedAt = 0f;
            hooked = null;
            closing = false;
            runner = null;
            LastLeaveReason = null;
            ConnectTimeoutSeconds = MenuConnectTimeoutSeconds;
            sceneLoad = null;
            leaving = false;
            Pending = DMSessionRole.None;
            Role = DMSessionRole.None;
            WasConnected = false;
            MenuMessage = null;
            AllowJoinDuringRound = false;
            MaxPlayers = MaxRoomSize;
            InviteOnly = false;
            IsSolo = false;
            Connection = DMConnection.Address;
            SteamHost = 0;
        }

        static NetworkManager Net => NetworkManager.Singleton;

        public static bool IsListening => Net != null && Net.IsListening;

        /// <summary>A client still knocking on the host's door.</summary>
        public static bool IsConnecting => IsListening && Net.IsClient && !Net.IsServer && !Net.IsConnectedClient;

        public static float ConnectingSeconds => IsConnecting ? Time.unscaledTime - connectStartedAt : 0f;

        /// <summary>Asked for a room or in one: the menus stay closed.</summary>
        public static bool InRoom => Pending != DMSessionRole.None || IsListening || IsLoadingScene || closing;

        /// <summary>Play alone: no Steam needed, nobody can join.</summary>
        public static void HostSolo()
        {
            MaxPlayers = 1;
            AllowJoinDuringRound = false;
            IsSolo = true;
            InviteOnly = false;
            Connection = DMConnection.Address;
            Pending = DMSessionRole.Host;
            EnterGameScene();
        }

        /// <summary>A room for friends over Steam; its Steam lobby is made once the room is up.</summary>
        public static void HostWithFriends(int maxPlayers, bool inviteOnly, bool joinDuringRound = false)
        {
            AllowJoinDuringRound = joinDuringRound;
            MaxPlayers = Mathf.Clamp(maxPlayers, 2, MaxRoomSize);
            IsSolo = false;
            InviteOnly = inviteOnly;
            Connection = DMConnection.Steam;
            Pending = DMSessionRole.Host;
            EnterGameScene();
        }

        /// <summary>Connect to a friend's room over Steam (after joining its lobby, <see cref="DMSteamLobby"/>).</summary>
        public static void JoinFriend(ulong hostSteamId)
        {
            SteamHost = hostSteamId;
            IsSolo = false;
            Connection = DMConnection.Steam;
            ConnectTimeoutSeconds = SteamConnectTimeoutSeconds;
            Pending = DMSessionRole.Client;
            EnterGameScene();
        }

        /// <summary>Show a message on the menu (now if it is up, otherwise when it comes back).</summary>
        public static void ShowMenuMessage(string message)
        {
            MenuMessage = message;
        }

        /// <summary>Join by IP address. Development and tests only: players join friends through Steam.</summary>
        public static void Join(string address)
        {
            Address = string.IsNullOrWhiteSpace(address) ? "127.0.0.1" : address.Trim();
            IsSolo = false;
            Connection = DMConnection.Address;
            ConnectTimeoutSeconds = MenuConnectTimeoutSeconds;
            DMSettings settings = DMSettings.Current;
            settings.lastAddress = Address;
            settings.Save();
            Pending = DMSessionRole.Client;
            EnterGameScene();
        }

        /// <summary>Rooms open in the waiting room. A scene that already has a network (one played directly) opens it there.</summary>
        static void EnterGameScene()
        {
            leaving = false;
            if (Net != null && !Net.IsListening)
            {
                StartPending();
                return;
            }
            sceneLoad = SceneManager.LoadSceneAsync(RoomScene, LoadSceneMode.Single);
        }

        /// <summary>
        /// Host: someone is still coming in (a dream must not start under them): knocking, let in but not connected, or
        /// in the room's Steam lobby but not in the room yet.
        /// </summary>
        public static bool HasPendingJoins
        {
            get
            {
                if (Approved.Count > 0)
                {
                    return true;
                }
                NetworkManager net = Net;
                if (net == null || !net.IsServer)
                {
                    return false;
                }
                return net.PendingClients.Count > 0 || DMSteamLobby.HasMembersComingIn(net.ConnectedClientsIds.Count);
            }
        }

        /// <summary>
        /// The game scene is up: start what the menu asked for. Dev and test runs can ask from the command line
        /// instead (-dmhost, -dmclient[=IP]). Returns false (with <see cref="MenuMessage"/>) when the network would not start.
        /// </summary>
        public static bool StartPending()
        {
            if (Pending == DMSessionRole.None)
            {
                return false;
            }
            NetworkManager net = Net;
            if (net == null)
            {
                Fail("이 씬에는 네트워크가 없습니다");
                return false;
            }
            if (net.IsListening)
            {
                Pending = DMSessionRole.None;
                return true;
            }

            DMSessionRole role = Pending;
            Pending = DMSessionRole.None;
            Hook(net);
            net.NetworkConfig.ConnectionApproval = true;
            net.ConnectionApprovalCallback = Approve;
            string nickname = DMSettings.Current.EnsureNickname();
            net.NetworkConfig.ConnectionData = Payload(Application.version, nickname, Connection == DMConnection.Steam ? DMSteam.MySteamId : 0, DMSettings.Current.EnsureLook());
            ForgetPlayers();
            Memory.Clear();
            approvedAt = 0f;
            WasConnected = false;
            LastLeaveReason = null;
            if (Connection == DMConnection.Steam && !DMSteam.TryStart())
            {
                Fail(DMSteam.LastError);
                return false;
            }
            bool started = Connection == DMConnection.Steam ? StartOverSteam(net, role) : StartOverAddress(net, role);
            if (!started)
            {
                Fail(Connection == DMConnection.Steam
                    ? (role == DMSessionRole.Host ? "Steam으로 방을 만들지 못했습니다" : "Steam으로 접속을 시작하지 못했습니다")
                    : (role == DMSessionRole.Host ? $"방을 만들지 못했습니다. 포트 {Port}을 다른 프로그램이 쓰고 있는지 확인해 주세요" : "접속을 시작하지 못했습니다. 주소를 확인해 주세요"));
                return false;
            }
            Role = role;
            DMRoomFlow.Hook(net);
            return true;
        }

        static bool StartOverAddress(NetworkManager net, DMSessionRole role)
        {
            var transport = net.GetComponent<UnityTransport>();
            net.NetworkConfig.NetworkTransport = transport;
            if (role == DMSessionRole.Host)
            {
                // Alone: listen on this PC only, so nobody on the network can even knock, and on any free port
                // (port 0: the system picks one), so another program on 7777 cannot stop a solo game.
                transport.SetConnectionData("127.0.0.1", IsSolo ? (ushort)0 : Port, IsSolo ? "127.0.0.1" : "0.0.0.0");
                return net.StartHost();
            }
            transport.SetConnectionData(Address, Port);
            transport.ConnectTimeoutMS = 1000;
            transport.MaxConnectAttempts = Mathf.CeilToInt(ConnectTimeoutSeconds);
            connectStartedAt = Time.unscaledTime;
            return net.StartClient();
        }

        static bool StartOverSteam(NetworkManager net, DMSessionRole role)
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
                    DMSteamLobby.CreateForRoom(MaxPlayers, InviteOnly);
                }
                return hosted;
            }
            transport.TargetSteamId = SteamHost;
            connectStartedAt = Time.unscaledTime;
            return net.StartClient();
        }

        /// <summary>
        /// Dev and test hooks: -dmhost hosts at once, -dmclient=IP joins at once. With -dmsteam both go over Steam
        /// instead, and -dmclient takes the host's Steam ID (the host prints it as "hosting over Steam as ...").
        /// </summary>
        public static bool AskFromCommandLine()
        {
            bool steam = DMArgs.Has("dmsteam");
            Connection = steam ? DMConnection.Steam : DMConnection.Address;
            IsSolo = false;
            if (DMArgs.Has("dmhost"))
            {
                MaxPlayers = MaxRoomSize;
                Pending = DMSessionRole.Host;
                return true;
            }
            if (DMArgs.TryGet("dmclient=", out string ip))
            {
                if (steam)
                {
                    if (!ulong.TryParse(ip, out ulong hostId))
                    {
                        MenuMessage = "-dmsteam과 함께 쓰는 -dmclient에는 방장의 Steam ID(숫자)를 넣어 주세요";
                        Connection = DMConnection.Address;
                        return false;
                    }
                    SteamHost = hostId;
                }
                Address = ip;
                ConnectTimeoutSeconds = CommandLineConnectTimeoutSeconds;
                Pending = DMSessionRole.Client;
                return true;
            }
            if (DMArgs.Has("dmclient"))
            {
                ConnectTimeoutSeconds = CommandLineConnectTimeoutSeconds;
                Pending = DMSessionRole.Client;
                return true;
            }
            return false;
        }

        /// <summary>Go where <see cref="AskFromCommandLine"/> asked: start at once in the game scene, or load it first.</summary>
        public static void EnterAskedRoom()
        {
            if (Pending != DMSessionRole.None)
            {
                EnterGameScene();
            }
        }

        /// <summary>Leave the room (or stop knocking) and go back to the menu. The host closes the room for everyone.</summary>
        public static void Leave(string message = null) => Leave(message, false);

        /// <param name="keepLobby">Stay in the room's Steam lobby (a player waiting there for the next waiting room).</param>
        static void Leave(string message, bool keepLobby)
        {
            if (leaving)
            {
                return;
            }
            leaving = true;
            Pending = DMSessionRole.None;
            if (!keepLobby)
            {
                DMSteamLobby.LeaveRoom();
            }
            if (!string.IsNullOrEmpty(message))
            {
                MenuMessage = message;
                LastLeaveReason = message;
            }
            NetworkManager net = Net;
            Role = DMSessionRole.None;
            ForgetPlayers();
            if (net == null)
            {
                GoToMenu();
                return;
            }
            Unhook(net);
            bool hostWithPlayers = net.IsListening && net.IsServer && net.ConnectedClientsIds.Any(id => id != NetworkManager.ServerClientId);
            if (!hostWithPlayers)
            {
                if (net.IsListening)
                {
                    net.Shutdown();
                }
                // A fresh one comes with the game scene next time.
                UnityEngine.Object.Destroy(net.gameObject);
                GoToMenu();
                return;
            }
            // Tell everyone first, then let Netcode's own shutdown wait for them to go before the network is removed.
            foreach (ulong clientId in net.ConnectedClientsIds.Where(id => id != NetworkManager.ServerClientId).ToList())
            {
                net.DisconnectClient(clientId, HostClosedRoom);
            }
            net.Shutdown();
            closing = true;
            if (runner == null)
            {
                runner = new GameObject("DM Session").AddComponent<Runner>();
                UnityEngine.Object.DontDestroyOnLoad(runner.gameObject);
            }
            runner.StartCoroutine(FinishClosing(net));
        }

        static void ForgetPlayers()
        {
            Names.Clear();
            Looks.Clear();
            Accounts.Clear();
            Approved.Clear();
        }

        static IEnumerator FinishClosing(NetworkManager net)
        {
            float until = Time.realtimeSinceStartup + CloseRoomTimeoutSeconds;
            while (net != null && net.ShutdownInProgress && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }
            if (net != null)
            {
                UnityEngine.Object.Destroy(net.gameObject);
            }
            closing = false;
            GoToMenu();
        }

        static void GoToMenu()
        {
            sceneLoad = SceneManager.LoadSceneAsync(MenuScene, LoadSceneMode.Single);
        }

        /// <summary>Runs the closing wait; lives across scenes, does nothing else.</summary>
        class Runner : MonoBehaviour
        {
        }

        /// <summary>Called every frame by the out-game UI: a client that knocks for too long gives up.</summary>
        public static void Tick()
        {
            if (sceneLoad != null && sceneLoad.isDone)
            {
                sceneLoad = null;
                leaving = false;
            }
            if (IsConnecting)
            {
                if (Net.IsApproved)
                {
                    // Let in: now loading the room and syncing, which a slow PC may take a while over.
                    if (approvedAt <= 0f)
                    {
                        approvedAt = Time.unscaledTime;
                    }
                    if (Time.unscaledTime - approvedAt > SyncTimeoutSeconds)
                    {
                        Leave("방에 들어가는 데 너무 오래 걸려 그만두었습니다. 다시 참가해 주세요");
                    }
                }
                else if (ConnectingSeconds > ConnectTimeoutSeconds + 2f)
                {
                    Leave(ReasonForPlayer(null, false, Connection == DMConnection.Steam ? null : Address));
                }
            }
            DropApprovedWhoNeverArrived();
        }

        /// <summary>Host: someone let in long ago who still has not finished coming in is dropped, so dreams can start.</summary>
        static void DropApprovedWhoNeverArrived()
        {
            NetworkManager net = Net;
            if (net == null || !net.IsServer || Approved.Count == 0)
            {
                return;
            }
            foreach (KeyValuePair<ulong, float> entry in Approved.ToList())
            {
                if (Time.unscaledTime - entry.Value > ApprovedTimeoutSeconds)
                {
                    Approved.Remove(entry.Key);
                    Debug.Log($"[DreamMovers] client {entry.Key} was let in {ApprovedTimeoutSeconds:0} s ago and never arrived: dropped");
                    net.DisconnectClient(entry.Key, "방에 들어오는 데 너무 오래 걸려 연결이 끊겼습니다. 다시 참가해 주세요");
                }
            }
        }

        static void Fail(string message)
        {
            Pending = DMSessionRole.None;
            Leave(message);
        }

        // ---- Network events ----

        static void Hook(NetworkManager net)
        {
            if (hooked == net)
            {
                return;
            }
            if (hooked != null)
            {
                Unhook(hooked);
            }
            hooked = net;
            net.OnClientConnectedCallback += OnClientConnected;
            net.OnClientDisconnectCallback += OnClientDisconnected;
            net.OnTransportFailure += OnTransportFailure;
        }

        static void Unhook(NetworkManager net)
        {
            if (hooked != net)
            {
                return;
            }
            net.OnClientConnectedCallback -= OnClientConnected;
            net.OnClientDisconnectCallback -= OnClientDisconnected;
            net.OnTransportFailure -= OnTransportFailure;
            DMRoomFlow.Unhook();
            hooked = null;
        }

        static void OnClientConnected(ulong clientId)
        {
            if (Net == null)
            {
                return;
            }
            if (Net.IsServer)
            {
                Approved.Remove(clientId);
            }
            else if (clientId == Net.LocalClientId)
            {
                WasConnected = true;
            }
        }

        static void OnClientDisconnected(ulong clientId)
        {
            NetworkManager net = Net;
            if (net == null)
            {
                return;
            }
            if (net.IsServer)
            {
                // Under the name they sent, as the next join request is checked: in the room it may have got a "(2)".
                // Someone approved who never got in has not been in this dream.
                if (!DMRoomFlow.InWaitingRoom && Names.ContainsKey(clientId) && !Approved.ContainsKey(clientId))
                {
                    Memory.LeftDuringRound(DMRoomMemory.KeyFor(SteamIdFor(clientId), NameFor(clientId)));
                }
                Names.Remove(clientId);
                Looks.Remove(clientId);
                Accounts.Remove(clientId);
                Approved.Remove(clientId);
                return;
            }
            // A client only hears about itself: refused, dropped, or the host left.
            if (Connection == DMConnection.Steam && !WasConnected && net.DisconnectReason == RoundRunningRefusal && DMSteamLobby.WaitAgainFor(SteamHost))
            {
                // A dream started while we were connecting: back to waiting in the lobby, no message needed.
                Leave(null, true);
                return;
            }
            if (Connection == DMConnection.Steam && WasConnected && !HostSaidGoodbye(net.DisconnectReason) && DMSteamLobby.WaitAgainFor(SteamHost, true))
            {
                // The connection broke, nobody ended it: keep the seat in the lobby and go back in with the next waiting room.
                Debug.Log("[DreamMovers] connection lost: waiting to go back in");
                Leave(null, true);
                return;
            }
            Leave(ReasonForPlayer(net.DisconnectReason, WasConnected, Connection == DMConnection.Steam ? null : Address));
        }

        /// <summary>The host ended it (closed the room, sent the player away): its reasons are Korean, or Netcode's shutdown text.</summary>
        static bool HostSaidGoodbye(string reason) => !string.IsNullOrEmpty(reason)
            && (IsKorean(reason) || reason.IndexOf("shutting down", StringComparison.OrdinalIgnoreCase) >= 0);

        static bool IsKorean(string text) => text.Any(c => c >= '\uAC00' && c <= '\uD7A3');

        static void OnTransportFailure()
        {
            Leave(Net != null && Net.IsServer ? "네트워크 오류로 방이 닫혔습니다" : "네트워크 오류로 연결이 끊겼습니다");
        }

        /// <summary>
        /// What a dropped client is told. The host's own reasons are Korean and shown as they are; Netcode's English ones
        /// ("[Disconnect Event]...", "Disconnected due to host shutting down.") go to the log and become plain words.
        /// </summary>
        public static string ReasonForPlayer(string reason, bool wasConnected, string address)
        {
            if (!string.IsNullOrEmpty(reason) && IsKorean(reason))
            {
                return reason;
            }
            if (!string.IsNullOrEmpty(reason))
            {
                Debug.Log($"[DreamMovers] disconnected: {reason}");
                if (reason.IndexOf("shutting down", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return HostClosedRoom;
                }
            }
            if (wasConnected)
            {
                return "방장과 연결이 끊겼습니다";
            }
            // No address over Steam: the player joined a friend, not a typed address.
            return string.IsNullOrEmpty(address)
                ? "방장에게 접속하지 못했습니다. 방장이 방을 열어 두었는지 확인해 주세요"
                : $"{address}에 접속하지 못했습니다. 주소와 방장 상태를 확인해 주세요";
        }

        // ---- Who may come in ----

        public struct JoinRequest
        {
            public string Version;
            public string Nickname;
            /// <summary>The account the player says they are; the host checks it against the Steam connection.</summary>
            public ulong SteamId;
            /// <summary>The clothes picked last time.</summary>
            public DMLook Look;
        }

        public static byte[] Payload(string version, string nickname, ulong steamId = 0, DMLook look = default) =>
            Encoding.UTF8.GetBytes($"{version}\n{DMSettings.CleanNickname(nickname)}\n{steamId}\n{look.costume}\n{look.color}\n{look.hat}");

        public static JoinRequest ReadPayload(byte[] payload)
        {
            if (payload == null || payload.Length == 0 || payload.Length > 256)
            {
                return default;
            }
            string[] parts = Encoding.UTF8.GetString(payload).Split('\n');
            return new JoinRequest
            {
                Version = parts.Length > 0 ? parts[0] : null,
                Nickname = parts.Length > 1 ? DMSettings.CleanNickname(parts[1]) : string.Empty,
                SteamId = parts.Length > 2 && ulong.TryParse(parts[2], out ulong steamId) ? steamId : 0,
                Look = new DMLook(Number(parts, 3), Number(parts, 4), Number(parts, 5))
            };
        }

        static byte Number(string[] parts, int index) => parts.Length > index && byte.TryParse(parts[index], out byte number) ? number : (byte)0;

        /// <summary>The host's rule for a knocking player. Empty reason when let in.</summary>
        public static bool Evaluate(JoinRequest request, string hostVersion, int playersInRoom, int maxPlayers, bool roundRunning, bool allowDuringRound, out string reason)
        {
            if (string.IsNullOrEmpty(request.Version) || request.Version != hostVersion)
            {
                reason = $"게임 버전이 다릅니다 (방: {hostVersion}, 나: {(string.IsNullOrEmpty(request.Version) ? "알 수 없음" : request.Version)})";
                return false;
            }
            if (playersInRoom >= maxPlayers)
            {
                reason = $"방이 가득 찼습니다 (최대 {maxPlayers}명)";
                return false;
            }
            if (roundRunning && !allowDuringRound)
            {
                reason = RoundRunningRefusal;
                return false;
            }
            reason = string.Empty;
            return true;
        }

        static void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            NetworkManager net = Net;
            JoinRequest join = ReadPayload(request.Payload);
            bool isHost = net != null && request.ClientNetworkId == NetworkManager.ServerClientId;
            // Players let in on an earlier knock this frame are not in the connected list yet.
            int inRoom = net != null ? net.ConnectedClientsIds.Count + Approved.Keys.Count(id => !net.ConnectedClientsIds.Contains(id)) : 0;
            // Players come in only while the host sits in the waiting room (not in a dream, not mid scene change).
            bool roundRunning = !DMRoomFlow.InWaitingRoom;
            string reason = string.Empty;
            bool approved;
            if (closing)
            {
                // Knocked in the seconds the host spends telling everyone the room is closing.
                approved = false;
                reason = "방이 닫히는 중입니다";
            }
            else
            {
                string person = DMRoomMemory.KeyFor(join.SteamId, join.Nickname);
                // Mid-dream only while it is really running, and not for someone who dropped out of this very one.
                bool duringRound = AllowJoinDuringRound && !DMRoomFlow.IsChangingScene && !Memory.MustWait(person)
                    && DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing;
                approved = isHost || (IsWelcome(net, join, person, out reason)
                    && Evaluate(join, Application.version, inRoom, MaxPlayers, roundRunning, duringRound, out reason));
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
                    Approved[request.ClientNetworkId] = Time.unscaledTime;
                }
                Accounts[request.ClientNetworkId] = join.SteamId;
                Names[request.ClientNetworkId] = string.IsNullOrEmpty(join.Nickname) ? DefaultName(request.ClientNetworkId) : join.Nickname;
                Looks[request.ClientNetworkId] = join.Look;
            }
        }

        /// <summary>Not sent away before, and really the Steam account they say they are.</summary>
        static bool IsWelcome(NetworkManager net, JoinRequest join, string person, out string reason)
        {
            reason = string.Empty;
            if (Memory.IsKicked(person))
            {
                reason = KickedReason;
                return false;
            }
            var steam = net != null ? net.NetworkConfig.NetworkTransport as DMSteamTransport : null;
            if (steam != null && (!steam.IsConnectedAccount(join.SteamId) || Accounts.ContainsValue(join.SteamId)))
            {
                reason = "Steam 계정을 확인하지 못했습니다. 다시 참가해 주세요";
                return false;
            }
            return true;
        }

        /// <summary>Host: send a player away. They cannot come back while this room is open.</summary>
        public static bool Kick(ulong clientId)
        {
            NetworkManager net = Net;
            if (net == null || !net.IsServer || clientId == NetworkManager.ServerClientId || !net.ConnectedClientsIds.Contains(clientId))
            {
                return false;
            }
            Memory.Kick(DMRoomMemory.KeyFor(SteamIdFor(clientId), NameFor(clientId)));
            Debug.Log($"[DreamMovers] client {clientId} was sent away");
            net.DisconnectClient(clientId, KickedReason);
            return true;
        }

        /// <summary>Server: the Steam account of a player, 0 in rooms without Steam.</summary>
        public static ulong SteamIdFor(ulong clientId) => Accounts.TryGetValue(clientId, out ulong id) ? id : 0;

        static string DefaultName(ulong clientId) => $"플레이어 {clientId + 1}";

        /// <summary>Server: what a player came in wearing. The first of everything for one this game does not have.</summary>
        public static DMLook LookFor(ulong clientId) => Looks.TryGetValue(clientId, out DMLook look) && DMWardrobeData.Current.Has(look) ? look : default;

        /// <summary>Server: a player changed their name in the room.</summary>
        public static void SetName(ulong clientId, string name) => Names[clientId] = name;

        /// <summary>Server: the nickname a player sent when joining, or changed to since.</summary>
        public static string NameFor(ulong clientId) => Names.TryGetValue(clientId, out string name) ? name : DefaultName(clientId);
    }
}
