using System.Collections.Generic;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Fills a generated map (server): wardrobes, antiques, what the quest brings, and later the monsters. What goes where
    /// comes from the map's spawn slots and its seed, so the same seed gives the same dream.
    /// </summary>
    public sealed class DMLevelFiller : System.IDisposable
    {
        /// <summary>The butler starts in the chapel (GDD 6.3), or the deepest room if this layout has none.</summary>
        const string ButlerTheme = "Chapel";

        public struct Prefabs
        {
            public NetworkObject Valuable;
            public NetworkObject HidingSpot;
            public NetworkObject Butler;
            public NetworkObject BellHorse;
            public NetworkObject StainField;
            /// <summary>Beside the starts when there is cleaning to do: mop, bucket.</summary>
            public NetworkObject[] CleaningTools;
            /// <summary>Beside the starts when there are monsters to drive off.</summary>
            public NetworkObject[] Weapons;
            /// <summary>Beside the starts when there are frightened antiques.</summary>
            public NetworkObject[] Purifiers;
        }

        readonly PLGGenerator generator;
        /// <summary>Null when the dream was not picked on the quest board.</summary>
        readonly DMQuestData quest;
        readonly Prefabs prefabs;

        readonly DMDreamTasks tasks;
        /// <summary>Every antique and weapon with the place it was put.</summary>
        readonly List<(DMValuable Item, Vector3 Home)> placed = new List<(DMValuable, Vector3)>();
        readonly DMFearReturn returning;
        List<PLGSpawnSlot> itemSlots = new List<PLGSpawnSlot>();
        /// <summary>Which antiques have a quirk. Its own numbers: the seed also draws the map. Null: none do.</summary>
        System.Random quirkDice;

        public DMLevelFiller(PLGGenerator generator, DMQuestData quest, DMDreamTasks tasks, Prefabs prefabs)
        {
            this.generator = generator;
            this.quest = quest;
            this.tasks = tasks;
            this.prefabs = prefabs;
            returning = new DMFearReturn(PlaceAgain);
        }

        public void Dispose() => returning.Dispose();

        /// <summary>Antiques that should be in the map, and how many spawn spots were already blocked.</summary>
        public int ExpectedAntiques { get; private set; }
        public int BlockedAntiqueSpawns { get; private set; }
        public int Wardrobes { get; private set; }

        /// <summary>Wardrobes on every hiding spot, antiques on shuffled floor spots, then the stains to clean.</summary>
        public void PlaceThings(DMValuableSet set)
        {
            PLGRandomStream rng = generator.MakeContentStream();
            quirkDice = quest != null && quest.quirks ? new System.Random(generator.Seed ^ 0x9111) : null;

            // Wardrobes on every hiding spot: narrow ones for one doll, wide ones for two. Size is (width, height, depth) in m.
            Wardrobes = 0;
            (string Tag, Vector3 Size, int Capacity)[] kinds =
            {
                ("HideSmall", new Vector3(0.7f, 1.8f, 0.7f), 1),
                ("HideLarge", new Vector3(1.3f, 2.0f, 0.7f), 2),
            };
            foreach ((string tag, Vector3 size, int capacity) in kinds)
            {
                foreach (PLGSpawnSlot slot in generator.GetSpawnSlots(tag))
                {
                    NetworkObject spot = Object.Instantiate(prefabs.HidingSpot, slot.Pose.position, slot.Pose.rotation);
                    spot.GetComponent<DMHidingSpot>().Configure(size, capacity);
                    spot.Spawn(true);
                    ++Wardrobes;
                }
            }
            Physics.SyncTransforms();

            // Antiques: every piece the tasks ask for, the frightened ones, then the rest of the chapter's set, each once, on shuffled floor spots.
            itemSlots = generator.GetSpawnSlots("Item");
            if (set == null)
            {
                Debug.LogError("[DreamMovers] this dream has no valuable set: no antiques to place");
            }
            List<DMValuableData> antiques = tasks.Pieces();
            int asked = antiques.Count;
            List<DMValuableData> others = set != null ? set.CopyItems().FindAll(item => !antiques.Contains(item)) : new List<DMValuableData>();
            Shuffle(itemSlots, rng);
            Shuffle(others, rng);
            int scared = TakeScared(antiques, others, tasks.ScaredPieces());
            antiques.AddRange(others);
            // Every antique of the set should get a spot; fewer spots than antiques is a kit problem the tests report.
            ExpectedAntiques = antiques.Count;
            BlockedAntiqueSpawns = 0;
            DMHomeRooms.Sort(itemSlots, antiques, generator, DMGameState.Instance.Settings.homeRoomChance, new System.Random(generator.Seed ^ 0x4077));
            int count = Mathf.Min(itemSlots.Count, antiques.Count);
            for (int i = 0; i < count; ++i)
            {
                DMValuableData antique = antiques[i];
                Quaternion rotation = Quaternion.Euler(0f, rng.FRand() * 360f, 0f) * itemSlots[i].Pose.rotation;
                Vector3 position = itemSlots[i].Pose.position + Vector3.up * (antique.size.y * 0.5f + 0.01f);
                // Something already there (a wall, a wardrobe, another antique) would push the item off its spot.
                if (Physics.CheckBox(position, antique.size * 0.5f - Vector3.one * 0.01f, rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    ++BlockedAntiqueSpawns;
                    Debug.LogWarning($"[DreamMovers] antique spot {i} ({position}) is already blocked");
                }
                Place(antique, position, rotation, i < asked, i >= asked && i < asked + scared);
            }
            tasks.ScaredTotal = Mathf.Clamp(count - asked, 0, scared);
            Debug.Log($"[DreamMovers] generated level (seed {generator.Seed}): {count} of {ExpectedAntiques} antiques ({asked} asked for, {scared} frightened) on {itemSlots.Count} spots " +
                $"({BlockedAntiqueSpawns} spots blocked), {Wardrobes} wardrobes");
            if (tasks.Has(DMObjectiveKind.Clean))
            {
                PlaceCleaning(itemSlots, count);
            }
            else if (scared > 0)
            {
                // Empty until fear bursts somewhere.
                Object.Instantiate(prefabs.StainField, generator.transform.position, generator.transform.rotation).Spawn(true);
                // What bursts leaves stains: a mop someone has along needs a place to get clean.
                PlaceCleaningTools(tool => tool.GetComponent<DMCleanStation>() != null);
            }
            if (scared > 0)
            {
                PlaceBesideStarts(prefabs.Purifiers, -2.6f);
            }
            if (tasks.Has(DMObjectiveKind.Defeat))
            {
                PlaceBesideStarts(prefabs.Weapons, -3.6f);
            }
            PlaceFound(DMGameState.Instance.Settings.foundTools);
        }

        void Place(DMValuableData antique, Vector3 position, Quaternion rotation, bool sturdy, bool scared)
        {
            NetworkObject item = Object.Instantiate(prefabs.Valuable, position, rotation);
            var valuable = item.GetComponent<DMValuable>();
            valuable.InitFromData(antique);
            if (sturdy)
            {
                valuable.MakeSturdy();
            }
            if (scared)
            {
                valuable.Fear.MakeScared();
                returning.Watch(valuable.Fear, antique);
            }
            if (!sturdy && !scared && quirkDice != null && valuable.TryGetComponent(out DMQuirky quirky))
            {
                quirky.Give(quirky.Set.Draw(quirkDice));
            }
            item.Spawn(true);
            placed.Add((valuable, position));
            Physics.SyncTransforms();
        }

        /// <summary>The first few that one doll can lift go from the others to the antiques; the same again when there are not enough. How many.</summary>
        static int TakeScared(List<DMValuableData> antiques, List<DMValuableData> others, int wanted)
        {
            const float oneDollLifts = 20f;
            var chosen = new List<DMValuableData>();
            for (int i = 0; i < others.Count && chosen.Count < wanted; i++)
            {
                if (others[i].massKg <= oneDollLifts)
                {
                    chosen.Add(others[i]);
                }
            }
            others.RemoveAll(chosen.Contains);
            for (int i = 0, kinds = chosen.Count; kinds > 0 && chosen.Count < wanted; i++)
            {
                chosen.Add(chosen[i % kinds]);
            }
            antiques.AddRange(chosen);
            return chosen.Count;
        }

        /// <summary>A frightened antique that broke is back, on a free spot away from there and not right in front of anybody.</summary>
        void PlaceAgain(DMValuableData antique, Vector3 burstAt, float away)
        {
            const float awayFromDolls = 5f;
            int best = -1;
            float bestScore = float.MinValue;
            for (int i = 0; i < itemSlots.Count; i++)
            {
                PLGSpawnSlot slot = itemSlots[i];
                Vector3 spot = slot.Pose.position + Vector3.up * (antique.size.y * 0.5f + 0.01f);
                float far = Vector3.Distance(spot, burstAt);
                bool free = !Physics.CheckBox(spot, antique.size * 0.5f, slot.Pose.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                bool alone = DMDoll.All.TrueForAll(doll => Vector3.Distance(doll.transform.position, spot) > awayFromDolls);
                // Any spot that will do, by chance; without one, the least bad.
                float score = (free ? 1000f : 0f) + (alone ? 100f : 0f) + (far >= away ? 100f + Random.value : far * 0.1f);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }
            if (best >= 0)
            {
                Pose pose = itemSlots[best].Pose;
                Place(antique, pose.position + Vector3.up * (antique.size.y * 0.5f + 0.01f), pose.rotation, false, true);
                Debug.Log($"[DreamMovers] frightened {antique.displayName} is back, {Vector3.Distance(pose.position, burstAt):0} m from where it burst");
            }
        }

        /// <summary>A wrapped cosmetic on a spot nobody would see from the start; not one that is taken.</summary>
        public void PlaceCosmetic(DMCosmeticPickup prefab, DMCosmetic cosmetic)
        {
            const float half = 0.15f;
            const int farEnough = 6;
            var free = new List<Vector3>();
            foreach (PLGSpawnSlot slot in itemSlots)
            {
                Vector3 spot = slot.Pose.position;
                if (Physics.CheckSphere(spot + Vector3.up * (half + 0.03f), half, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !FindFloorBeside(ref spot))
                {
                    continue;
                }
                free.Add(spot);
            }
            if (free.Count == 0)
            {
                Debug.LogWarning($"[DreamMovers] no floor left for {cosmetic.displayName}");
                return;
            }
            // One of the farthest: there is a reason to look around.
            Vector3 start = generator.transform.position;
            free.Sort((a, b) => (b - start).sqrMagnitude.CompareTo((a - start).sqrMagnitude));
            Vector3 at = free[Random.Range(0, Mathf.Min(farEnough, free.Count))] + Vector3.up * half;
            DMCosmeticPickup pickup = Object.Instantiate(prefab, at, Quaternion.Euler(0f, Random.value * 360f, 0f));
            pickup.Wrap(cosmetic);
            pickup.NetworkObject.Spawn(true);
            Physics.SyncTransforms();
            Debug.Log($"[DreamMovers] {cosmetic.displayName} lies wrapped up at {at}");
        }

        /// <summary>One of each in a row beside the starts, across from the cleaning tools, so the task can always be done; for a bigger crew the first kind once more.</summary>
        void PlaceBesideStarts(NetworkObject[] tools, float x)
        {
            const int biggerCrew = 3;
            int extra = tools.Length > 0 && NetworkManager.Singleton.ConnectedClientsIds.Count >= biggerCrew ? 1 : 0;
            for (int i = 0; i < tools.Length + extra; i++)
            {
                Vector3 at = generator.transform.TransformPoint(new Vector3(x, 0.6f, -1.5f + i * 1.2f));
                NetworkObject tool = Object.Instantiate(tools[i % tools.Length], at, generator.transform.rotation);
                tool.Spawn(true);
                placed.Add((tool.GetComponent<DMValuable>(), at));
            }
        }

        void PlaceCleaningTools(System.Predicate<NetworkObject> which)
        {
            for (int i = 0; i < prefabs.CleaningTools.Length; i++)
            {
                if (!which(prefabs.CleaningTools[i]))
                {
                    continue;
                }
                // Along the wall behind the starts' line, clear of the delivery spot in the middle.
                Vector3 at = generator.transform.TransformPoint(new Vector3(3.6f, 1f, -1.5f + i * 1.2f));
                Object.Instantiate(prefabs.CleaningTools[i], at, generator.transform.rotation).Spawn(true);
            }
        }

        /// <summary>Tools lying around in any room (every item spot is in one, none where the dolls start).</summary>
        void PlaceFound(List<DMFoundTool> found)
        {
            foreach (DMFoundTool tool in found)
            {
                for (int i = 0; i < tool.count && tool.prefab != null; i++)
                {
                    // A tool only knows its shape once it exists: made far below the map, then laid down.
                    NetworkObject lies = Object.Instantiate(tool.prefab, Vector3.down * 200f, Quaternion.identity);
                    if (!TryFindRoomFor(BoundsOf(lies.transform), out Vector3 at, out Quaternion lying))
                    {
                        Debug.LogWarning($"[DreamMovers] no floor left for {tool.prefab.name}");
                        Object.Destroy(lies.gameObject);
                        break;
                    }
                    lies.transform.SetPositionAndRotation(at, lying);
                    lies.Spawn(true);
                    placed.Add((lies.GetComponent<DMValuable>(), at));
                    Physics.SyncTransforms();
                    Debug.Log($"[DreamMovers] {tool.prefab.name} lies at {at}");
                }
            }
        }

        /// <summary>Somewhere on the floor, lying on its side, clear of everything.</summary>
        bool TryFindRoomFor(Bounds body, out Vector3 at, out Quaternion lying)
        {
            const int turns = 8;
            Vector3 half = body.extents + Vector3.one * 0.03f;
            foreach (PLGSpawnSlot slot in Mixed(itemSlots))
            {
                Vector3 floor = slot.Pose.position;
                for (int beside = 0; beside < 2; beside++)
                {
                    float first = Random.value * 360f;
                    for (int i = 0; i < turns; i++)
                    {
                        // Its long side is its own height: laid down it is as high as it is deep.
                        lying = Quaternion.Euler(0f, first + 360f * i / turns, 0f) * Quaternion.Euler(90f, 0f, 0f);
                        Vector3 middle = floor + Vector3.up * (half.z + 0.02f);
                        if (!Physics.CheckBox(middle, half, lying, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        {
                            at = middle - lying * body.center;
                            return true;
                        }
                    }
                    if (beside == 0 && !FindFloorBeside(ref floor))
                    {
                        break;
                    }
                }
            }
            at = default;
            lying = Quaternion.identity;
            return false;
        }

        /// <summary>Everything one sees of it, around its own origin. It must stand upright.</summary>
        static Bounds BoundsOf(Transform thing)
        {
            Renderer[] parts = thing.GetComponentsInChildren<Renderer>();
            Bounds bounds = parts[0].bounds;
            foreach (Renderer part in parts)
            {
                bounds.Encapsulate(part.bounds);
            }
            bounds.center -= thing.position;
            return bounds;
        }

        static List<PLGSpawnSlot> Mixed(List<PLGSpawnSlot> slots)
        {
            var mixed = new List<PLGSpawnSlot>(slots);
            for (int i = mixed.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (mixed[i], mixed[j]) = (mixed[j], mixed[i]);
            }
            return mixed;
        }

        /// <summary>The tools beside the starts, and stains on the spots the antiques left free and beside the others.</summary>
        void PlaceCleaning(List<PLGSpawnSlot> spots, int usedSpots)
        {
            PlaceCleaningTools(tool => true);
            NetworkObject field = Object.Instantiate(prefabs.StainField, generator.transform.position, generator.transform.rotation);
            for (int i = 0; i < spots.Count; i++)
            {
                Vector3 floor = spots[i].Pose.position;
                if (i < usedSpots && !FindFloorBeside(ref floor))
                {
                    continue;
                }
                var point = new GameObject("StainSpot").AddComponent<DMStainSpawnPoint>();
                point.transform.SetParent(field.transform, false);
                point.transform.SetPositionAndRotation(floor + Vector3.up, Quaternion.identity);
            }
            field.Spawn(true);
            field.GetComponent<DMStainField>().ServerSpawnRandom(NetworkManager.Singleton.ConnectedClientsIds.Count);
        }

        /// <summary>Bare floor a step away from here, with nothing in between.</summary>
        static bool FindFloorBeside(ref Vector3 floor)
        {
            const float step = 1.3f;
            Vector3 above = floor + Vector3.up;
            for (int i = 0; i < 4; i++)
            {
                Vector3 beside = above + Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * step;
                if (!Physics.Linecast(above, beside, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && Physics.Raycast(beside, Vector3.down, out RaycastHit hit, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && Mathf.Abs(hit.point.y - floor.y) < 0.1f)
                {
                    floor = hit.point;
                    return true;
                }
            }
            return false;
        }

        /// <summary>Now and then: what fell out of the map goes back to its spot, and what burst turns up again. The tasks may need it.</summary>
        public void BringBack()
        {
            returning.Tick();
            const float lostBelow = 10f;
            foreach ((DMValuable item, Vector3 home) in placed)
            {
                if (item != null && item.IsSpawned && item.transform.position.y < home.y - lostBelow)
                {
                    Debug.LogWarning($"[DreamMovers] {item.DisplayName} fell out of the map and was put back");
                    item.Body.linearVelocity = Vector3.zero;
                    item.Body.angularVelocity = Vector3.zero;
                    item.Body.position = home;
                    item.transform.position = home;
                }
            }
        }

        /// <summary>Once the navmesh is ready: the bell horse on its post, the butler on its round.</summary>
        public void SpawnMonsters()
        {
            // Bell horse waits on the hub's post.
            List<PLGSpawnSlot> posts = generator.GetSpawnSlots("Guard");
            bool horse = posts.Count > 0 && (quest == null || quest.bellHorse);
            if (horse)
            {
                Object.Instantiate(prefabs.BellHorse, posts[0].Pose.position, posts[0].Pose.rotation).Spawn(true);
            }

            // Butler: starts in the chapel and walks a loop through every general room and the hub, and the attic if it is told to.
            bool toAttic = DMGameState.Instance.Settings.butlerVisitsAttic;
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
                if (role == PLGRole.Room || role == PLGRole.Hub || (toAttic && role == PLGRole.End))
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
                NetworkObject butler = Object.Instantiate(prefabs.Butler, patrol[0], Quaternion.identity);
                butler.GetComponent<DMButler>().SetPatrolPoints(patrol);
                butler.Spawn(true);
            }
            Debug.Log($"[DreamMovers] generated level monsters: horse {(horse ? "yes" : "no")}, butler patrols {(butlerWalks ? route.Count : 0)} rooms");
        }

        static void Shuffle<T>(List<T> list, PLGRandomStream rng)
        {
            for (int i = list.Count - 1; i > 0; --i)
            {
                int j = rng.RandRange(0, i);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
