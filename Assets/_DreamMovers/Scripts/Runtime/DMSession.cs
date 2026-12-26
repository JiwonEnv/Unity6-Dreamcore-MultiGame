using System.Collections;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamMovers
{
    /// <summary>
    /// Getting into a room and out of it: the menu asks to host or join, the game scene loads, the network starts, and
    /// leaving (or being dropped) shuts it down and goes back to the menu with the reason.
    /// Who the host lets in is up to <see cref="DMDoorkeeper"/>; how the network starts, over Steam or an IP address, is in
    /// <see cref="DMNetworkStart"/>.
    /// </summary>
    public static class DMSession
    {
        public const string MenuScene = "MainMenu";
        /// <summary>The dream (the generated map).</summary>
        public const string GameScene = "ProcGen";
        /// <summary>Where every room starts and comes back to between dreams.</summary>
        public const string RoomScene = DMRoomFlow.WaitingRoomScene;
        const ushort UsualPort = 7777;
        /// <summary>-dmport=N (dev builds and the editor): another one, so that several checks can run on one PC at once.</summary>
        public static ushort Port => DMArgs.TryGet("dmport=", out string text) && ushort.TryParse(text, out ushort asked) && asked > 0 ? asked : UsualPort;
        public const int MaxRoomSize = 4;
        /// <summary>A player who has not connected after this long gives up (the transport alone would try for a minute).</summary>
        public const float MenuConnectTimeoutSeconds = 12f;
        /// <summary>-dmclient runs start next to a host that may still be loading: wait as long as the transport would.</summary>
        public const float CommandLineConnectTimeoutSeconds = 60f;
        /// <summary>Longest a closing host waits for its players to receive "the room was closed".</summary>
        const float CloseRoomTimeoutSeconds = 6f;
        /// <summary>
        /// Once let in, a player has this long to load the room and sync before giving up (client) — loading a slow
        /// PC's waiting room is not counted in the connect timeout.
        /// </summary>
        public const float SyncTimeoutSeconds = 60f;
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
        /// <summary>Host: monsters of this room may speak with a player's voice (<see cref="DMVoiceKeeper"/>).</summary>
        public static bool AllowVoiceMimic { get; set; } = true;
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
            DMRoomPlayers.Clear();
            DMDoorkeeper.Memory.Clear();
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
            DMJoinRetry.Forget();
            AllowJoinDuringRound = false;
            AllowVoiceMimic = true;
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
            DMJoinRetry.Forget();
            MaxPlayers = 1;
            AllowJoinDuringRound = false;
            IsSolo = true;
            InviteOnly = false;
            Connection = DMConnection.Address;
            Pending = DMSessionRole.Host;
            EnterGameScene();
        }

        /// <summary>A room for friends over Steam; its Steam lobby is made once the room is up.</summary>
        public static void HostWithFriends(int maxPlayers, bool inviteOnly, bool joinDuringRound = false, bool voiceMimic = true)
        {
            DMJoinRetry.Forget();
            AllowJoinDuringRound = joinDuringRound;
            AllowVoiceMimic = voiceMimic;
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
            DMJoinRetry.Remember(() => Join(Address));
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
            if (net == null && IsLoadingScene)
            {
                // Asked for before the menu was back: this is the menu coming up, and the room's scene is right behind it.
                return false;
            }
            if (net == null)
            {
                Fail(DMConnectionMessages.NoNetworkInScene);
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
            net.ConnectionApprovalCallback = DMDoorkeeper.Approve;
            string nickname = DMSettings.Current.EnsureNickname();
            net.NetworkConfig.ConnectionData = DMJoinRequest.Payload(Application.version, nickname, Connection == DMConnection.Steam ? DMSteam.MySteamId : 0, DMSettings.Current.EnsureLook());
            DMRoomPlayers.Clear();
            DMDoorkeeper.Memory.Clear();
            approvedAt = 0f;
            WasConnected = false;
            LastLeaveReason = null;
            if (Connection == DMConnection.Steam && !DMSteam.TryStart())
            {
                Fail(DMSteam.LastError);
                return false;
            }
            if (role == DMSessionRole.Client)
            {
                connectStartedAt = Time.unscaledTime;
            }
            bool started = Connection == DMConnection.Steam ? DMNetworkStart.OverSteam(net, role) : DMNetworkStart.OverAddress(net, role);
            if (!started)
            {
                Fail(DMConnectionMessages.CouldNotStart(role == DMSessionRole.Host, Connection == DMConnection.Steam, Port));
                return false;
            }
            Role = role;
            DMRoomFlow.Hook(net);
            return true;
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
                        MenuMessage = DMConnectionMessages.NeedsHostSteamId;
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
            DMRoomPlayers.Clear();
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
                net.DisconnectClient(clientId, DMConnectionMessages.HostClosedRoom);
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
            sceneLoad.completed += _ => RemoveLateNetwork();
        }

        /// <summary>
        /// A scene that was still loading when the room ended cannot be called off: it comes up before the menu does, and
        /// the network it brings outlives it. Left there, the next room would open in the menu (<see cref="EnterGameScene"/>).
        /// </summary>
        static void RemoveLateNetwork()
        {
            foreach (NetworkManager late in UnityEngine.Object.FindObjectsByType<NetworkManager>(FindObjectsSortMode.None))
            {
                if (!late.IsListening)
                {
                    UnityEngine.Object.Destroy(late.gameObject);
                }
            }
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
                        Leave(DMConnectionMessages.TooSlow);
                    }
                }
                else if (ConnectingSeconds > ConnectTimeoutSeconds + 2f)
                {
                    Leave(DMConnectionMessages.ReasonForPlayer(null, false, Connection == DMConnection.Steam ? null : Address));
                }
            }
            DMDoorkeeper.DropWhoNeverArrived();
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
            // Also for a room that did not start here (a scene played directly): no scene change outlives its room.
            DMRoomFlow.Unhook();
            if (hooked != net)
            {
                return;
            }
            net.OnClientConnectedCallback -= OnClientConnected;
            net.OnClientDisconnectCallback -= OnClientDisconnected;
            net.OnTransportFailure -= OnTransportFailure;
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
                DMRoomPlayers.Arriving.Remove(clientId);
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
                if (!DMRoomFlow.InWaitingRoom && DMRoomPlayers.IsKnown(clientId) && !DMRoomPlayers.Arriving.ContainsKey(clientId))
                {
                    DMDoorkeeper.Memory.LeftDuringRound(DMRoomMemory.KeyFor(DMRoomPlayers.SteamIdFor(clientId), DMRoomPlayers.NameFor(clientId)));
                }
                DMRoomPlayers.Remove(clientId);
                return;
            }
            // A client only hears about itself: refused, dropped, or the host left.
            if (Connection == DMConnection.Steam && !WasConnected && net.DisconnectReason == DMConnectionMessages.RoundRunning && DMSteamLobby.WaitAgainFor(SteamHost))
            {
                // A dream started while we were connecting: back to waiting in the lobby, no message needed.
                Leave(null, true);
                return;
            }
            if (Connection == DMConnection.Steam && WasConnected && !DMConnectionMessages.HostSaidGoodbye(net.DisconnectReason) && DMSteamLobby.WaitAgainFor(SteamHost, true))
            {
                // The connection broke, nobody ended it: keep the seat in the lobby and go back in with the next waiting room.
                Debug.Log("[DreamMovers] connection lost: waiting to go back in");
                Leave(null, true);
                return;
            }
            Leave(DMConnectionMessages.ReasonForPlayer(net.DisconnectReason, WasConnected, Connection == DMConnection.Steam ? null : Address));
        }

        static void OnTransportFailure()
        {
            Leave(DMConnectionMessages.NetworkError(Net != null && Net.IsServer));
        }
    }
}
