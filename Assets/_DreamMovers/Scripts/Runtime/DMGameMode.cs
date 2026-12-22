using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// One dream run, server only: the dream's tasks (<see cref="DMObjectiveSet"/>, carrying for now) are measured and
    /// synced, the timer is the dream's stability. Completing every task opens the way out (<see cref="DMEscapePoint"/>), and
    /// everyone still on their feet gathering there wins; a dream without an escape point is won right away. Running out
    /// of stability (or everyone caught) fails; after a short summary everyone goes back to the workshop (<see cref="DMRoomFlow"/>).
    /// On a generated map it fills the layout (wardrobes, antiques), waits for the navmesh, then spawns the monsters and
    /// starts the timer. Ported from the UE5 ADMGameMode.
    /// </summary>
    public class DMGameMode : MonoBehaviour
    {
        /// <summary>The butler starts in the chapel (GDD 6.3), or the deepest room if this layout has none.</summary>
        const string ButlerTheme = "Chapel";

        public static DMGameMode Instance { get; private set; }

        [Header("Prefabs (made by Dream Movers > Build Gameplay Prefabs)")]
        [SerializeField] NetworkObject gameStatePrefab;
        [SerializeField] NetworkObject dollPrefab;
        [SerializeField] NetworkObject valuablePrefab;
        [SerializeField] NetworkObject cottonBallPrefab;
        [SerializeField] NetworkObject hidingSpotPrefab;
        [SerializeField] NetworkObject butlerPrefab;
        [SerializeField] NetworkObject bellHorsePrefab;

        [Header("Scene")]
        [Tooltip("Empty when the scene has no generated map (a hand-built level).")]
        [SerializeField] PLGGenerator generator;
        [SerializeField] Transform[] playerStarts;

        [Header("Round")]
        [SerializeField, Min(10f)] float roundSeconds = 720f;
        [Tooltip("이 꿈에 놓이는 골동품 목록 (생성 맵).")]
        [SerializeField] DMValuableSet valuableSet;
        [Tooltip("This dream's tasks. The round is won when every active one is complete.")]
        [SerializeField] DMObjectiveSet objectiveSet = new DMObjectiveSet();
        [SerializeField, Min(1f)] float summarySeconds = 8f;
        [Tooltip("A generated map whose navmesh is not ready after this long aborts the round instead of starting it.")]
        [SerializeField, Min(1f)] float navReadyTimeoutSeconds = 30f;

        int mapValue;
        bool mapReady;
        int expectedAntiques;
        int blockedAntiqueSpawns;
        int wardrobes;
        bool started;
        Coroutine prepare;
        Coroutine check;
        Coroutine returning;
        /// <summary>Set when the dream was picked on the workshop's quest board; its numbers replace the scene's.</summary>
        DMQuestData quest;
        readonly List<DMObjective> activeObjectives = new List<DMObjective>();
        /// <summary>Players who are disconnecting: Netcode still lists them for a moment, but they no longer count.</summary>
        readonly HashSet<ulong> leaving = new HashSet<ulong>();
        readonly List<DMObjectiveProgress> measured = new List<DMObjectiveProgress>();

        public int MapValue => mapValue;
        /// <summary>Generated maps: antiques that should be in the map, and how many spawn spots were already blocked.</summary>
        public int ExpectedAntiques => expectedAntiques;
        public int BlockedAntiqueSpawns => blockedAntiqueSpawns;
        public int Wardrobes => wardrobes;
        public PLGGenerator Generator => generator;
        /// <summary>Tests: the solo doll may be caught on purpose without the round failing at once.</summary>
        public bool IgnoreAllDown { get; set; }

        void Awake()
        {
            Instance = this;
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
                mapReady = true;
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
            PopulateGeneratedLevel();
            SpawnMissingDolls();
            mapValue = DMValuable.All.Sum(v => v.CurrentValue);
            mapReady = true;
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
                    SpawnGeneratedMonsters();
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

        void BeginRound()
        {
            Tasks.GetActive(activeObjectives);
            if (activeObjectives.Count == 0)
            {
                Debug.LogWarning("[DreamMovers] round started with no active objectives");
            }
            State.StartRound(quest != null ? quest.roundSeconds : roundSeconds);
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
            yield return new WaitForSeconds(summarySeconds);
            // Refused while another scene change is under way (that one leaves this scene anyway): otherwise try again.
            while (Net != null && Net.IsServer && !DMRoomFlow.IsChangingScene && !DMRoomFlow.LeaveDream())
            {
                yield return new WaitForSeconds(1f);
            }
        }

        DMObjectiveSet Tasks => quest != null ? quest.objectives : objectiveSet;

        // ---- Content ----

        static void Shuffle<T>(List<T> list, PLGRandomStream rng)
        {
            for (int i = list.Count - 1; i > 0; --i)
            {
                int j = rng.RandRange(0, i);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        void PopulateGeneratedLevel()
        {
            PLGRandomStream rng = generator.MakeContentStream();

            // Wardrobes on every hiding spot: narrow ones for one doll, wide ones for two. Size is (width, height, depth) in m.
            wardrobes = 0;
            (string Tag, Vector3 Size, int Capacity)[] kinds =
            {
                ("HideSmall", new Vector3(0.7f, 1.8f, 0.7f), 1),
                ("HideLarge", new Vector3(1.3f, 2.0f, 0.7f), 2),
            };
            foreach ((string tag, Vector3 size, int capacity) in kinds)
            {
                foreach (PLGSpawnSlot slot in generator.GetSpawnSlots(tag))
                {
                    NetworkObject spot = Instantiate(hidingSpotPrefab, slot.Pose.position, slot.Pose.rotation);
                    spot.GetComponent<DMHidingSpot>().Configure(size, capacity);
                    spot.Spawn(true);
                    ++wardrobes;
                }
            }
            Physics.SyncTransforms();

            // Antiques: the chapter's set, each once, on shuffled floor spots.
            List<PLGSpawnSlot> itemSlots = generator.GetSpawnSlots("Item");
            DMValuableSet set = quest != null && quest.valuables != null ? quest.valuables : valuableSet;
            if (set == null)
            {
                Debug.LogError("[DreamMovers] this dream has no valuable set: no antiques to place");
            }
            List<DMValuableData> antiques = set != null ? set.CopyItems() : new List<DMValuableData>();
            Shuffle(itemSlots, rng);
            Shuffle(antiques, rng);
            // Every antique of the set should get a spot; fewer spots than antiques is a kit problem the tests report.
            expectedAntiques = antiques.Count;
            blockedAntiqueSpawns = 0;
            int count = Mathf.Min(itemSlots.Count, antiques.Count);
            for (int i = 0; i < count; ++i)
            {
                DMValuableData antique = antiques[i];
                Quaternion rotation = Quaternion.Euler(0f, rng.FRand() * 360f, 0f) * itemSlots[i].Pose.rotation;
                Vector3 position = itemSlots[i].Pose.position + Vector3.up * (antique.size.y * 0.5f + 0.01f);
                // Something already there (a wall, a wardrobe, another antique) would push the item off its spot.
                if (Physics.CheckBox(position, antique.size * 0.5f - Vector3.one * 0.01f, rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    ++blockedAntiqueSpawns;
                    Debug.LogWarning($"[DreamMovers] antique spot {i} ({position}) is already blocked");
                }
                NetworkObject item = Instantiate(valuablePrefab, position, rotation);
                item.GetComponent<DMValuable>().InitFromData(antique);
                item.Spawn(true);
                Physics.SyncTransforms();
            }
            Debug.Log($"[DreamMovers] generated level (seed {generator.Seed}): {count} of {expectedAntiques} antiques on {itemSlots.Count} spots " +
                $"({blockedAntiqueSpawns} spots blocked), {wardrobes} wardrobes");
            PlaceQuestThings(itemSlots, count);
        }

        /// <summary>What only this quest has: tools beside the starts, and stains on the spots the antiques left free.</summary>
        void PlaceQuestThings(List<PLGSpawnSlot> spots, int usedSpots)
        {
            if (quest == null)
            {
                return;
            }
            for (int i = 0; i < quest.startProps.Count; i++)
            {
                if (quest.startProps[i] != null)
                {
                    // Along the wall behind the starts' line, clear of the delivery spot in the middle.
                    Vector3 at = generator.transform.TransformPoint(new Vector3(3.6f, 1f, -1.5f + i * 1.2f));
                    Instantiate(quest.startProps[i], at, generator.transform.rotation).Spawn(true);
                }
            }
            if (quest.stainField == null)
            {
                return;
            }
            NetworkObject field = Instantiate(quest.stainField, generator.transform.position, generator.transform.rotation);
            for (int i = usedSpots; i < spots.Count; i++)
            {
                var point = new GameObject("StainSpot").AddComponent<DMStainSpawnPoint>();
                point.transform.SetParent(field.transform, false);
                point.transform.SetPositionAndRotation(spots[i].Pose.position + Vector3.up, Quaternion.identity);
            }
            field.Spawn(true);
            field.GetComponent<DMStainField>().ServerSpawnRandom(Net.ConnectedClientsIds.Count);
        }

        void SpawnGeneratedMonsters()
        {
            // Bell horse waits on the hub's post.
            List<PLGSpawnSlot> posts = generator.GetSpawnSlots("Guard");
            bool horse = posts.Count > 0 && (quest == null || quest.bellHorse);
            if (horse)
            {
                Instantiate(bellHorsePrefab, posts[0].Pose.position, posts[0].Pose.rotation).Spawn(true);
            }

            // Butler: starts in the chapel and walks a loop through every general room and the hub.
            PLGLayout layout = generator.Layout;
            IReadOnlyList<PLGModuleDef> defs = generator.Modules;
            IReadOnlyList<PLGTheme> themes = generator.Themes;
            bool IsChapel(int module) => module >= 0 && layout.Modules[module].Theme >= 0 && layout.Modules[module].Theme < themes.Count
                && themes[layout.Modules[module].Theme].Name == ButlerTheme;

            var route = new List<int>();
            int butlerRoom = PLG.IndexNone;
            for (int i = 0; i < layout.Modules.Count; ++i)
            {
                PLGPlacedModule placed = layout.Modules[i];
                if (placed.Removed)
                {
                    continue;
                }
                PLGRole role = defs[placed.Def].Role;
                if (role == PLGRole.Room || role == PLGRole.Hub)
                {
                    route.Add(i);
                }
                if (role == PLGRole.Room)
                {
                    bool deeper = butlerRoom == PLG.IndexNone || placed.Depth > layout.Modules[butlerRoom].Depth;
                    if (IsChapel(i) || (!IsChapel(butlerRoom) && deeper))
                    {
                        butlerRoom = i;
                    }
                }
            }
            bool butlerWalks = butlerRoom != PLG.IndexNone && (quest == null || quest.butler);
            if (butlerWalks)
            {
                // Start the loop at the butler's own room.
                int first = route.IndexOf(butlerRoom);
                var patrol = new List<Vector3>();
                for (int k = 0; k < route.Count; ++k)
                {
                    patrol.Add(generator.GetModulePose(route[(first + k) % route.Count]).position);
                }
                NetworkObject butler = Instantiate(butlerPrefab, patrol[0], Quaternion.identity);
                butler.GetComponent<DMButler>().SetPatrolPoints(patrol);
                butler.Spawn(true);
            }
            Debug.Log($"[DreamMovers] generated level monsters: horse {(horse ? "yes" : "no")}, butler patrols {(butlerWalks ? route.Count : 0)} rooms");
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
            if (State == null || !mapReady)
            {
                return;
            }
            if (leaving.Count > 0)
            {
                leaving.RemoveWhere(id => !Net.ConnectedClientsIds.Contains(id));
            }
            int players = Net.ConnectedClientsIds.Count - leaving.Count;
            DMStainField field = DMStainField.Instance;
            var context = new DMObjectiveContext(players, mapValue, State.CollectedValue,
                field != null ? field.Count : 0, field != null ? field.CleanedCount : 0);
            Tasks.GetActive(activeObjectives);
            measured.Clear();
            foreach (DMObjective objective in activeObjectives)
            {
                measured.Add(objective.Measure(context));
            }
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
                if (IsRoundWon())
                {
                    State.EndRound(DMRoundState.Success);
                }
                else if (State.RemainingSeconds <= 0f || AreAllPlayersDown())
                {
                    // The dream woke up (time and banking drained it) before everyone was out, or nobody is left to do them.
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
