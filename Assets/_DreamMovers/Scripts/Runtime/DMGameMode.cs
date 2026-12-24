using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// One dream run, server only: the dream's tasks (<see cref="DMObjectiveSet"/>, drawn from the quest's seed) are measured and
    /// synced, the timer is the dream's stability. Completing every task opens the way out (<see cref="DMEscapePoint"/>), and
    /// everyone still on their feet gathering there wins; a dream without an escape point is won right away. Running out
    /// of stability (or everyone caught) fails; after a short summary everyone goes back to the workshop (<see cref="DMRoomFlow"/>).
    /// On a generated map it fills the layout (wardrobes, antiques), waits for the navmesh, then spawns the monsters and
    /// starts the timer. Ported from the UE5 ADMGameMode.
    /// </summary>
    public class DMGameMode : MonoBehaviour
    {
        public static DMGameMode Instance { get; private set; }

        [Header("Prefabs (made by Dream Movers > Build Gameplay Prefabs)")]
        [SerializeField] NetworkObject gameStatePrefab;
        [SerializeField] NetworkObject dollPrefab;
        [SerializeField] NetworkObject valuablePrefab;
        [SerializeField] NetworkObject cottonBallPrefab;
        [SerializeField] NetworkObject hidingSpotPrefab;
        [SerializeField] NetworkObject butlerPrefab;
        [SerializeField] NetworkObject bellHorsePrefab;
        [Tooltip("청소가 할 일에 있을 때 놓는 얼룩 장부.")]
        [SerializeField] NetworkObject stainFieldPrefab;
        [Tooltip("청소가 할 일에 있을 때 시작 지점 옆에 놓는 도구 (대걸레, 양동이).")]
        [SerializeField] NetworkObject[] cleaningTools = new NetworkObject[0];
        [Tooltip("퇴치가 할 일에 있을 때 시작 지점 옆에 놓는 무기. 사람이 많으면 첫 번째를 하나 더 놓는다.")]
        [SerializeField] NetworkObject[] weapons = new NetworkObject[0];

        [Header("Scene")]
        [Tooltip("Empty when the scene has no generated map (a hand-built level).")]
        [SerializeField] PLGGenerator generator;
        [SerializeField] Transform[] playerStarts;

        [Header("Round")]
        [Tooltip("한 판의 제한 시간(쓴다면)과 결과 화면 시간.")]
        [SerializeField] DMRoundSettings settings;
        [Tooltip("이 꿈에 놓이는 골동품 목록 (생성 맵).")]
        [SerializeField] DMValuableSet valuableSet;
        [Tooltip("의뢰 없이 이 씬을 바로 열었을 때 나올 수 있는 할 일. 의뢰로 오면 의뢰의 것을 쓴다.")]
        [SerializeField] DMObjectiveSet objectiveSet = new DMObjectiveSet();

        /// <summary>The settings' own, or -dmnavtimeout= (tests).</summary>
        float navReadyTimeoutSeconds;
        int mapValue;
        /// <summary>Generated maps only, from when the map is built.</summary>
        DMLevelFiller filler;
        bool started;
        Coroutine prepare;
        Coroutine check;
        Coroutine returning;
        /// <summary>Set when the dream was picked on the workshop's quest board; its numbers replace the scene's.</summary>
        DMQuestData quest;
        /// <summary>From when the map is filled.</summary>
        DMDreamTasks tasks;
        /// <summary>Players who are disconnecting: Netcode still lists them for a moment, but they no longer count.</summary>
        readonly HashSet<ulong> leaving = new HashSet<ulong>();
        readonly List<DMObjectiveProgress> measured = new List<DMObjectiveProgress>();

        public int MapValue => mapValue;
        /// <summary>Generated maps: antiques that should be in the map, and how many spawn spots were already blocked.</summary>
        public int ExpectedAntiques => filler?.ExpectedAntiques ?? 0;
        public int BlockedAntiqueSpawns => filler?.BlockedAntiqueSpawns ?? 0;
        public int Wardrobes => filler?.Wardrobes ?? 0;
        public PLGGenerator Generator => generator;
        /// <summary>Tests: the solo doll may be caught on purpose without the round failing at once.</summary>
        public bool IgnoreAllDown { get; set; }

        void Awake()
        {
            Instance = this;
            navReadyTimeoutSeconds = settings.navReadyTimeoutSeconds;
            if (DMArgs.TryGet("dmnavtimeout=", out string timeout) && float.TryParse(timeout, out float seconds))
            {
                navReadyTimeoutSeconds = seconds;
            }
        }

        void OnEnable()
        {
            StartCoroutine(HookNetwork());
        }

        IEnumerator HookNetwork()
        {
            while (NetworkManager.Singleton == null)
            {
                yield return null;
            }
            NetworkManager manager = NetworkManager.Singleton;
            manager.OnServerStarted += OnServerStarted;
            manager.OnClientConnectedCallback += OnClientConnected;
            manager.OnClientDisconnectCallback += OnClientDisconnected;
            if (manager.IsServer && !started)
            {
                OnServerStarted();
            }
        }

        void OnDestroy()
        {
            NetworkManager manager = NetworkManager.Singleton;
            if (manager != null)
            {
                manager.OnServerStarted -= OnServerStarted;
                manager.OnClientConnectedCallback -= OnClientConnected;
                manager.OnClientDisconnectCallback -= OnClientDisconnected;
            }
            if (generator != null)
            {
                generator.Generated -= OnGenerated;
            }
            tasks?.Dispose();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        static NetworkManager Net => NetworkManager.Singleton;
        static DMGameState State => DMGameState.Instance;

        void OnServerStarted()
        {
            if (started)
            {
                return;
            }
            started = true;
            StartCoroutine(StartWhenEveryoneIsHere());
        }

        IEnumerator StartWhenEveryoneIsHere()
        {
            // Sent here from the waiting room: build only once every player has this scene, so their dolls land on it.
            while (DMRoomFlow.IsChangingScene)
            {
                yield return null;
            }
            if (State == null)
            {
                // This scene was played directly (editor, tests): the room's state starts here and stays for the session.
                Instantiate(gameStatePrefab).Spawn();
            }
            quest = DMWorkshop.Instance != null ? DMWorkshop.Instance.ActiveQuest : null;

            if (generator == null)
            {
                // A hand-built map is ready as it is.
                SpawnMissingDolls();
                mapValue = DMValuable.All.Sum(v => v.CurrentValue);
                DrawTasks(0);
                DMStainField field = FindFirstObjectByType<DMStainField>();
                if (field != null)
                {
                    while (field != null && !field.IsSpawned) yield return null;
                    if (field != null) field.ServerSpawnRandom(Net.ConnectedClientsIds.Count);
                }
                BeginRound();
                yield break;
            }
            generator.IsAuthority = true;
            if (quest != null)
            {
                generator.FixSeed(DMWorkshop.Instance.ActiveSeed);
            }
            generator.Generated += OnGenerated;
            // Start runs now: it picks the seed (or -plgseed) and builds; OnGenerated takes it from there.
            generator.enabled = true;
        }

        void OnGenerated(PLGGenerator built, bool succeeded)
        {
            if (!Net.IsServer)
            {
                return;
            }
            built.GetComponent<DMLevelSync>()?.MarkServerBuilt(succeeded);
            State.Prepare(succeeded ? built.Seed : 0);
            if (!succeeded)
            {
                AbortRound($"level generation failed (seed {built.Seed})");
                return;
            }
            // Antiques settle and the target is known while the navmesh builds; the timer and the monsters wait for it.
            DrawTasks(built.Seed);
            filler = new DMLevelFiller(built, quest, tasks, new DMLevelFiller.Prefabs
            {
                Valuable = valuablePrefab, HidingSpot = hidingSpotPrefab, Butler = butlerPrefab, BellHorse = bellHorsePrefab,
                StainField = stainFieldPrefab, CleaningTools = cleaningTools, Weapons = weapons
            });
            filler.PlaceThings(quest != null ? quest.valuables : valuableSet);
            SpawnMissingDolls();
            mapValue = DMValuable.All.Sum(v => v.CurrentValue);
            MeasureObjectives();
            if (prepare != null)
            {
                StopCoroutine(prepare);
            }
            prepare = StartCoroutine(WaitForNavigation());
        }

        IEnumerator WaitForNavigation()
        {
            float since = Time.time;
            // The navmesh has to look ready on two polls in a row, so a build that is about to start is not mistaken for done.
            int readyPolls = 0;
            while (true)
            {
                yield return new WaitForSeconds(0.25f);
                if (generator == null)
                {
                    AbortRound("the level generator disappeared");
                    yield break;
                }
                readyPolls = generator.IsNavigationReady(out string why) ? readyPolls + 1 : 0;
                float waited = Time.time - since;
                if (readyPolls >= 2)
                {
                    // Everyone goes in together: the clock and the monsters wait for the slowest PC, within reason.
                    DMConnectionWatch watch = DMConnectionWatch.Instance;
                    if (watch != null && watch.Settings != null && !watch.EveryoneBuilt(State.LevelBuild) && waited < watch.Settings.mapWaitSeconds)
                    {
                        continue;
                    }
                    Debug.Log($"[DreamMovers] generated level ready after {waited:0.00} s: starting the round");
                    filler.SpawnMonsters();
                    BeginRound();
                    yield break;
                }
                if (waited > navReadyTimeoutSeconds)
                {
                    AbortRound($"navigation not ready after {waited:0.0} s ({why})");
                    yield break;
                }
            }
        }

        /// <summary>The list the board showed for this quest; played directly, one from the scene's own settings.</summary>
        void DrawTasks(int seed)
        {
            tasks?.Dispose();
            List<DMDreamTask> lines = quest != null ? quest.DrawTasks(DMWorkshop.Instance.ActiveSeed) : objectiveSet.Draw(seed, valuableSet);
            tasks = new DMDreamTasks(State, lines, Net.ConnectedClientsIds.Count);
        }

        void BeginRound()
        {
            if (tasks.Lines.Count == 0)
            {
                Debug.LogWarning("[DreamMovers] round started with no tasks");
            }
            float seconds = quest != null ? quest.roundSeconds : settings.roundSeconds;
            State.StartRound(settings.limitTime ? seconds : 0f);
            // Friends may walk in during the dream only if the host said so when making the room.
            DMSteamLobby.SetPhase(DMSession.AllowJoinDuringRound);
            MeasureObjectives();
            if (check != null)
            {
                StopCoroutine(check);
            }
            check = StartCoroutine(CheckRound());
        }

        void AbortRound(string reason)
        {
            Debug.LogError($"[DreamMovers] round aborted: {reason}");
            State.AbortRound(reason);
            // No round to play: show why for a moment, then everyone goes back to where they came from (and the
            // Steam lobby says so, so friends waiting there come in).
            LeaveSoon();
        }

        void LeaveSoon()
        {
            if (returning == null)
            {
                returning = StartCoroutine(ReturnAfterSummary());
            }
        }

        IEnumerator ReturnAfterSummary()
        {
            yield return new WaitForSeconds(settings.summarySeconds);
            // Refused while another scene change is under way (that one leaves this scene anyway): otherwise try again.
            while (Net != null && Net.IsServer && !DMRoomFlow.IsChangingScene && !DMRoomFlow.LeaveDream())
            {
                yield return new WaitForSeconds(1f);
            }
        }

        // ---- Players ----

        void OnClientConnected(ulong clientId)
        {
            if (!Net.IsServer)
            {
                return;
            }
            if (generator == null || generator.IsGenerated)
            {
                SpawnDoll(clientId, StartPosition(Net.ConnectedClientsIds.Count - 1), StartRotation());
            }
            MeasureObjectives();
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (Net != null && Net.IsServer)
            {
                leaving.Add(clientId);
                MeasureObjectives();
            }
        }

        Vector3 StartPosition(int index)
        {
            if (playerStarts == null || playerStarts.Length == 0)
            {
                return Vector3.up;
            }
            Transform start = playerStarts[Mathf.Abs(index) % playerStarts.Length];
            return start.position;
        }

        Quaternion StartRotation()
        {
            return playerStarts != null && playerStarts.Length > 0 ? playerStarts[0].rotation : Quaternion.identity;
        }

        /// <summary>Every connected player without a doll or a cotton ball gets a doll at a start.</summary>
        void SpawnMissingDolls()
        {
            int index = 0;
            foreach (ulong clientId in Net.ConnectedClientsIds)
            {
                if (DMDoll.ForClient(clientId) == null && DMCottonBall.ForClient(clientId) == null)
                {
                    SpawnDoll(clientId, StartPosition(index), StartRotation());
                }
                ++index;
            }
        }

        void SpawnDoll(ulong clientId, Vector3 position, Quaternion rotation)
        {
            if (DMDoll.ForClient(clientId) != null)
            {
                return;
            }
            NetworkObject doll = Instantiate(dollPrefab, position, rotation);
            doll.SpawnAsPlayerObject(clientId, true);
        }

        /// <summary>Server: a caught doll bursts into a cotton ball teammates can carry to the extraction zone.</summary>
        public void SpawnCottonBall(ulong clientId, Vector3 position, float yaw)
        {
            NetworkObject ball = Instantiate(cottonBallPrefab, position, Quaternion.Euler(0f, yaw, 0f));
            ball.GetComponent<DMCottonBall>().SetDownedPlayer(clientId, yaw);
            ball.Spawn(true);
        }

        /// <summary>Gives a caught player a fresh doll here (feet). False when the player is gone or already up.</summary>
        public bool RevivePlayer(ulong clientId, Vector3 location)
        {
            if (!Net.ConnectedClientsIds.Contains(clientId) || DMDoll.ForClient(clientId) != null)
            {
                return false;
            }
            SpawnDoll(clientId, location, StartRotation());
            DMSounds.PlayForEveryone(DMSoundCue.Revived, location);
            return true;
        }

        // ---- Round ----

        void MeasureObjectives()
        {
            // Before the map is filled there is nothing to measure against. A map without antiques (a cleaning-only dream) is still measured.
            if (State == null || tasks == null)
            {
                return;
            }
            if (leaving.Count > 0)
            {
                leaving.RemoveWhere(id => !Net.ConnectedClientsIds.Contains(id));
            }
            int players = Net.ConnectedClientsIds.Count - leaving.Count;
            tasks.Measure(players, dollPrefab.GetComponent<DMGrab>().MaxLiftKg, measured);
            State.SetObjectives(measured);
        }

        void Update()
        {
            // Every frame while playing, so the HUD shows a banked antique at once; unchanged tasks send nothing.
            if (Net != null && Net.IsServer && State != null && State.RoundState == DMRoundState.Playing)
            {
                MeasureObjectives();
                MeasureEscape();
            }
        }

        /// <summary>
        /// Counts the dolls at the escape point once it is open. True when everyone still on their feet is there; caught
        /// players (cotton balls) are not waited for.
        /// </summary>
        bool MeasureEscape()
        {
            DMEscapePoint escape = DMEscapePoint.Instance;
            if (!State.EscapeOpen || escape == null)
            {
                return false;
            }
            int inside = 0;
            int needed = 0;
            foreach (ulong id in Net.ConnectedClientsIds)
            {
                DMDoll doll = DMDoll.ForClient(id);
                bool caught = doll != null ? doll.IsDowned : DMCottonBall.ForClient(id) != null;
                if (caught || leaving.Contains(id))
                {
                    continue;
                }
                // Someone whose doll is still on its way is waited for, too.
                ++needed;
                if (doll != null && !doll.IsHiding && escape.Contains(doll.Center))
                {
                    ++inside;
                }
            }
            State.SetEscapeCount(inside, needed);
            return needed > 0 && inside == needed;
        }

        /// <summary>The tasks are done: open the way out, or, in a dream without one, this is the win.</summary>
        bool IsRoundWon()
        {
            if (State.AreObjectivesComplete && !State.EscapeOpen)
            {
                if (DMEscapePoint.Instance == null)
                {
                    return true;
                }
                State.OpenEscape();
            }
            return MeasureEscape();
        }

        IEnumerator CheckRound()
        {
            while (true)
            {
                yield return new WaitForSeconds(0.5f);
                if (State == null || State.RoundState != DMRoundState.Playing)
                {
                    continue;
                }
                // Measure right here: an antique banked this frame (which also pulls the timer in) must count before
                // the timer is looked at, or a last-second delivery could end in a failure.
                MeasureObjectives();
                filler?.BringBackFallen();
                if (IsRoundWon())
                {
                    State.EndRound(DMRoundState.Success);
                }
                else if ((State.HasTimeLimit && State.RemainingSeconds <= 0f) || AreAllPlayersDown())
                {
                    // Nobody is left to do them, or (with a time limit) the dream woke up before everyone was out.
                    State.EndRound(DMRoundState.Failed);
                }
                else
                {
                    continue;
                }
                if (DMWorkshop.Instance != null)
                {
                    DMWorkshop.Instance.FinishRound(State.RoundState == DMRoundState.Success);
                }
                LeaveSoon();
                yield break;
            }
        }

        bool AreAllPlayersDown()
        {
            // Only once someone has actually been caught, so players still joining do not count as down.
            if (IgnoreAllDown || DMCottonBall.Balls.Count == 0)
            {
                return false;
            }
            return Net.ConnectedClientsIds.All(id => DMDoll.ForClient(id) == null);
        }
    }
}
