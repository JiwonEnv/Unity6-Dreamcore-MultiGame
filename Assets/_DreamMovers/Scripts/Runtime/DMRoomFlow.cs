using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamMovers
{
    /// <summary>
    /// The loop between the waiting room and the dream: the host starts a dream from the waiting room, and every round
    /// ends back there. Scenes change through Netcode's scene manager, so every player follows the host and a player
    /// who joins later lands in whatever scene the host is in. Players are only let in while the host sits in the
    /// waiting room and no scene change is under way (<see cref="InWaitingRoom"/>).
    /// </summary>
    public static class DMRoomFlow
    {
        public const string WaitingRoomScene = "WaitingRoom";
        public const string DreamScene = DMSession.GameScene;

        static NetworkManager hooked;
        static bool changing;
        static string target;

        /// <summary>A scene change is under way (host: until every player has loaded; player: until this machine has).</summary>
        public static bool IsChangingScene => changing;

        /// <summary>The scene change under way heads into the dream (otherwise back to the waiting room).</summary>
        public static bool GoingToDream => changing && target == DreamScene;

        /// <summary>This machine is in the waiting room and staying there: the only time the room takes new players.</summary>
        public static bool InWaitingRoom => !changing && SceneManager.GetActiveScene().name == WaitingRoomScene;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            hooked = null;
            changing = false;
            target = null;
        }

        /// <summary>Called once the network has started (host or player).</summary>
        public static void Hook(NetworkManager net)
        {
            if (hooked == net || net == null || net.SceneManager == null)
            {
                return;
            }
            Unhook();
            hooked = net;
            net.SceneManager.OnSceneEvent += OnSceneEvent;
        }

        /// <summary>The room ended for this machine.</summary>
        public static void Unhook()
        {
            if (hooked != null && hooked.SceneManager != null)
            {
                hooked.SceneManager.OnSceneEvent -= OnSceneEvent;
            }
            hooked = null;
            changing = false;
            target = null;
        }

        /// <summary>Host: from the waiting room into a new dream. False when not possible right now (someone still coming
        /// in or choosing a character).</summary>
        public static bool StartDream()
        {
            if (!InWaitingRoom || DMSession.HasPendingJoins || (DMGameState.Instance != null && !DMGameState.Instance.EveryoneReady))
            {
                return false;
            }
            return Load(DreamScene);
        }

        /// <summary>Host: the round is over, everyone back to the waiting room.</summary>
        public static bool ReturnToWaitingRoom() => Load(WaitingRoomScene);

        static bool Load(string scene)
        {
            NetworkManager net = NetworkManager.Singleton;
            if (net == null || !net.IsServer || changing || net.SceneManager == null)
            {
                return false;
            }
            Hook(net);
            SceneEventProgressStatus status = net.SceneManager.LoadScene(scene, LoadSceneMode.Single);
            if (status != SceneEventProgressStatus.Started)
            {
                Debug.LogWarning($"[DreamMovers] could not load {scene}: {status}");
                return false;
            }
            changing = true;
            target = scene;
            // Friends who accept an invite from now on wait in the Steam lobby until the room is back.
            DMSteamLobby.SetPhase(false);
            Debug.Log($"[DreamMovers] loading {scene} for everyone");
            return true;
        }

        static void OnSceneEvent(SceneEvent sceneEvent)
        {
            NetworkManager net = hooked;
            if (net == null)
            {
                return;
            }
            switch (sceneEvent.SceneEventType)
            {
                case SceneEventType.Load when sceneEvent.ClientId == net.LocalClientId && !net.IsServer:
                    changing = true;
                    target = sceneEvent.SceneName;
                    break;
                case SceneEventType.LoadComplete when sceneEvent.ClientId == net.LocalClientId && !net.IsServer:
                    changing = false;
                    break;
                case SceneEventType.LoadEventCompleted when net.IsServer:
                    changing = false;
                    DropPlayersWhoTimedOut(net, sceneEvent.ClientsThatTimedOut);
                    if (sceneEvent.SceneName == WaitingRoomScene)
                    {
                        DMSteamLobby.SetPhase(true);
                    }
                    break;
            }
        }

        static void DropPlayersWhoTimedOut(NetworkManager net, List<ulong> timedOut)
        {
            if (timedOut == null)
            {
                return;
            }
            foreach (ulong clientId in timedOut)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    net.DisconnectClient(clientId, "다음 장소를 불러오지 못해 방에서 나왔습니다");
                }
            }
        }
    }
}
