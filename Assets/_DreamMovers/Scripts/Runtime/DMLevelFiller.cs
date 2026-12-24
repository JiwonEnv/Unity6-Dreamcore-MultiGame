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
    public class DMLevelFiller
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
        }

        readonly PLGGenerator generator;
        /// <summary>Null when the dream was not picked on the quest board.</summary>
        readonly DMQuestData quest;
        readonly Prefabs prefabs;

        readonly DMDreamTasks tasks;
        /// <summary>Every antique and weapon with the place it was put.</summary>
        readonly List<(DMValuable Item, Vector3 Home)> placed = new List<(DMValuable, Vector3)>();

        public DMLevelFiller(PLGGenerator generator, DMQuestData quest, DMDreamTasks tasks, Prefabs prefabs)
        {
            this.generator = generator;
            this.quest = quest;
            this.tasks = tasks;
            this.prefabs = prefabs;
        }

        /// <summary>Antiques that should be in the map, and how many spawn spots were already blocked.</summary>
        public int ExpectedAntiques { get; private set; }
        public int BlockedAntiqueSpawns { get; private set; }
        public int Wardrobes { get; private set; }

        /// <summary>Wardrobes on every hiding spot, antiques on shuffled floor spots, then the stains to clean.</summary>
        public void PlaceThings(DMValuableSet set)
        {
            PLGRandomStream rng = generator.MakeContentStream();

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

            // Antiques: every piece the tasks ask for, then the rest of the chapter's set, each once, on shuffled floor spots.
            List<PLGSpawnSlot> itemSlots = generator.GetSpawnSlots("Item");
            if (set == null)
            {
                Debug.LogError("[DreamMovers] this dream has no valuable set: no antiques to place");
            }
            List<DMValuableData> antiques = tasks.Pieces();
            int asked = antiques.Count;
            List<DMValuableData> others = set != null ? set.CopyItems().FindAll(item => !antiques.Contains(item)) : new List<DMValuableData>();
            Shuffle(itemSlots, rng);
            Shuffle(others, rng);
            antiques.AddRange(others);
            // Every antique of the set should get a spot; fewer spots than antiques is a kit problem the tests report.
            ExpectedAntiques = antiques.Count;
            BlockedAntiqueSpawns = 0;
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
                NetworkObject item = Object.Instantiate(prefabs.Valuable, position, rotation);
                var valuable = item.GetComponent<DMValuable>();
                valuable.InitFromData(antique);
                if (i < asked)
                {
                    valuable.MakeSturdy();
                }
                item.Spawn(true);
                placed.Add((valuable, position));
                Physics.SyncTransforms();
            }
            Debug.Log($"[DreamMovers] generated level (seed {generator.Seed}): {count} of {ExpectedAntiques} antiques ({asked} asked for) on {itemSlots.Count} spots " +
                $"({BlockedAntiqueSpawns} spots blocked), {Wardrobes} wardrobes");
            if (tasks.Has(DMObjectiveKind.Clean))
            {
                PlaceCleaning(itemSlots, count);
            }
            if (tasks.Has(DMObjectiveKind.Defeat))
            {
                PlaceWeapons();
            }
        }

        /// <summary>One of each beside the starts, across from the cleaning tools, so the task can always be done; for a bigger crew the first kind once more.</summary>
        void PlaceWeapons()
        {
            const int biggerCrew = 3;
            int extra = prefabs.Weapons.Length > 0 && NetworkManager.Singleton.ConnectedClientsIds.Count >= biggerCrew ? 1 : 0;
            for (int i = 0; i < prefabs.Weapons.Length + extra; i++)
            {
                Vector3 at = generator.transform.TransformPoint(new Vector3(-3.6f, 0.6f, -1.5f + i * 1.2f));
                NetworkObject weapon = Object.Instantiate(prefabs.Weapons[i % prefabs.Weapons.Length], at, generator.transform.rotation);
                weapon.Spawn(true);
                placed.Add((weapon.GetComponent<DMValuable>(), at));
            }
        }

        /// <summary>The tools beside the starts, and stains on the spots the antiques left free and beside the others.</summary>
        void PlaceCleaning(List<PLGSpawnSlot> spots, int usedSpots)
        {
            for (int i = 0; i < prefabs.CleaningTools.Length; i++)
            {
                // Along the wall behind the starts' line, clear of the delivery spot in the middle.
                Vector3 at = generator.transform.TransformPoint(new Vector3(3.6f, 1f, -1.5f + i * 1.2f));
                Object.Instantiate(prefabs.CleaningTools[i], at, generator.transform.rotation).Spawn(true);
            }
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

        /// <summary>What fell out of the map goes back to its spot: the tasks may need it.</summary>
        public void BringBackFallen()
        {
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
