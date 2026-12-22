using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A place between dreams, server only: every player walks around as a doll here and friends can come in. In the
    /// waiting room the host presses the interact key to take everyone to the workshop (<see cref="DMRoomFlow"/>); the
    /// workshop has this too, and dreams start from its quest board (<see cref="DMWorkshop"/>).
    /// The room's game state (players, round) lives on across scenes; here it is set to "waiting".
    /// </summary>
    public class DMWaitingRoom : MonoBehaviour
    {
        public static DMWaitingRoom Instance { get; private set; }

        [Header("Prefabs (made by Dream Movers > Build Gameplay Prefabs)")]
        [SerializeField] NetworkObject gameStatePrefab;
        [SerializeField] NetworkObject dollPrefab;

        [Header("Scene")]
        [SerializeField] Transform[] playerStarts;

        bool begun;
        bool ready;

        /// <summary>Host: the room is set up (state waiting, dolls out).</summary>
        public bool IsReady => ready;

        /// <summary>Host: everyone can move on now (nobody still coming in or choosing a character, no scene change under way).</summary>
        public bool CanStart => ready && Net != null && Net.IsServer && DMRoomFlow.InWaitingRoom && !DMSession.HasPendingJoins
            && DMGameState.Instance != null && DMGameState.Instance.EveryoneReady;

        static NetworkManager Net => NetworkManager.Singleton;

        void Awake()
        {
            Instance = this;
        }

        void OnEnable()
        {
            StartCoroutine(HookNetwork());
        }

        IEnumerator HookNetwork()
        {
            while (Net == null)
            {
                yield return null;
            }
            Net.OnServerStarted += Begin;
            Net.OnClientConnectedCallback += OnClientConnected;
            if (Net.IsServer)
            {
                Begin();
            }
        }

        void OnDestroy()
        {
            if (Net != null)
            {
                Net.OnServerStarted -= Begin;
                Net.OnClientConnectedCallback -= OnClientConnected;
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Begin()
        {
            if (begun)
            {
                return;
            }
            begun = true;
            StartCoroutine(SetUp());
        }

        IEnumerator SetUp()
        {
            // Coming back from a dream: wait until every player has the room loaded before handing out dolls.
            while (DMRoomFlow.IsChangingScene)
            {
                yield return null;
            }
            if (DMGameState.Instance == null)
            {
                // The first scene of the room: the state is made here and stays for the whole session.
                Instantiate(gameStatePrefab).Spawn();
            }
            DMGameState.Instance.EnterWaiting();
            DMGameState.Instance.RestartChoosingClock();
            DMWorkshop workshop = DMWorkshop.Instance;
            if (workshop != null)
            {
                if (DMRoomFlow.InWorkshop)
                {
                    workshop.EnterWorkshop();
                }
                else
                {
                    workshop.EnterWaitingRoom();
                }
            }
            int index = 0;
            foreach (ulong clientId in Net.ConnectedClientsIds)
            {
                SpawnDoll(clientId, index++);
            }
            ready = true;
            DMSteamLobby.SetPhase(true);
        }

        void OnClientConnected(ulong clientId)
        {
            if (ready && Net.IsServer)
            {
                SpawnDoll(clientId, FreeStart());
            }
        }

        /// <summary>The first start nobody stands on (someone who left frees theirs), else the one after the players.</summary>
        int FreeStart()
        {
            if (playerStarts == null)
            {
                return 0;
            }
            for (int i = 0; i < playerStarts.Length; i++)
            {
                if (playerStarts[i] == null)
                {
                    continue;
                }
                bool taken = false;
                foreach (DMDoll doll in DMDoll.All)
                {
                    if (doll != null && (doll.transform.position - playerStarts[i].position).sqrMagnitude < 1f)
                    {
                        taken = true;
                        break;
                    }
                }
                if (!taken)
                {
                    return i;
                }
            }
            return Net.ConnectedClientsIds.Count - 1;
        }

        void SpawnDoll(ulong clientId, int index)
        {
            if (DMDoll.ForClient(clientId) != null)
            {
                return;
            }
            Transform start = playerStarts != null && playerStarts.Length > 0 ? playerStarts[Mathf.Abs(index) % playerStarts.Length] : null;
            Vector3 position = start != null ? start.position : Vector3.up;
            Quaternion rotation = start != null ? start.rotation : Quaternion.identity;
            NetworkObject doll = Instantiate(dollPrefab, position, rotation);
            doll.SpawnAsPlayerObject(clientId, true);
        }

        /// <summary>Server: the host pressed the interact key here. The workshop has its quest board for that.</summary>
        public void TryStart()
        {
            if (CanStart)
            {
                DMRoomFlow.EnterWorkshop();
            }
        }
    }
}
