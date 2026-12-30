using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamMovers
{
    /// <summary>
    /// The loop waiting room, workshop, dream: the host opens the workshop from the waiting room, leaves for dreams from
    /// there, and every round ends back in the workshop (in the waiting room once the run is over, see <see cref="DMWorkshop"/>). Scenes change through Netcode's scene manager, so every player follows the host and a player
    /// who joins later lands in whatever scene the host is in. Players are only let in while the host sits between dreams,
    /// in the waiting room or the workshop, and no scene change is under way (<see cref="InWaitingRoom"/>).
    /// </summary>
    public static class DMRoomFlow
    {
        public const string WaitingRoomScene = "WaitingRoom";
        public const string WorkshopScene = "Workshop";
        /// <summary>Where a quest leads that names no map of its own (<see cref="DMQuestData.map"/>).</summary>
        public const string UsualDreamScene = DMSession.GameScene;

        static NetworkManager hooked;
        static bool changing;
        static string target;

        /// <summary>A scene change is under way (host: until every player has loaded; player: until this machine has).</summary>
        public static bool IsChangingScene => changing;

        /// <summary>The scene change under way heads into the dream (whichever place that is; otherwise back to the waiting room).</summary>
        public static bool GoingToDream => changing && !IsBetweenDreams(target);

        public static bool GoingToWorkshop => changing && target == WorkshopScene;

        /// <summary>
        /// This machine is between dreams and staying there, in the waiting room or the workshop: the only time the room
        /// takes new players and clothes can change.
        /// </summary>
        public static bool InWaitingRoom => !changing && IsBetweenDreams(SceneManager.GetActiveScene().name);

        /// <summary>This machine is in the workshop and staying there.</summary>
        public static bool InWorkshop => !changing && SceneManager.GetActiveScene().name == WorkshopScene;

        /// <summary>
        /// The room is still there. Ask after waiting for a scene change: when the room closes on the way (someone leaves,
        /// the connection breaks) the change is called off, too, and nothing must be set up any more.
        /// </summary>
        public static bool IsRoomOpen => NetworkManager.Singleton is NetworkManager net && net != null && net.IsListening && !net.ShutdownInProgress;

        static bool IsBetweenDreams(string scene) => scene == WaitingRoomScene || scene == WorkshopScene;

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

        /// <summary>Everyone is here.</summary>
        static bool CanMoveOn => InWaitingRoom && !DMDoorkeeper.HasPendingJoins;

        /// <summary>Host: from the workshop (or straight from the waiting room) into a new dream. False when not possible
        /// right now (someone still coming in).</summary>
        /// <param name="scene">The place it is in.</param>
        public static bool StartDream(string scene) => CanMoveOn && Load(scene);

        /// <summary>Host: from the waiting room to the workshop, with the same conditions.</summary>
        public static bool EnterWorkshop() => CanMoveOn && !InWorkshop && Load(WorkshopScene);

        /// <summary>Host: the round is over; everyone back to the workshop, or to the waiting room when no run is under way.</summary>
        public static bool LeaveDream() => Load(DMWorkshop.Instance != null && DMWorkshop.Instance.IsOpen ? WorkshopScene : WaitingRoomScene);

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
                    if (IsBetweenDreams(sceneEvent.SceneName))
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
                    net.DisconnectClient(clientId, DMText.Key("다음 장소를 불러오지 못해 방에서 나왔습니다"));
                }
            }
        }
    }
}
