using System.Collections.Generic;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The antiques of a dream: what the tasks ask for, the frightened ones and the rest, each on a spot of its own.</summary>
    public sealed class DMAntiqueFiller : System.IDisposable
    {
        readonly PLGGenerator generator;
        readonly DMDreamTasks tasks;
        readonly NetworkObject prefab;
        readonly float liftKg;
        readonly DMPlacedThings placed;
        readonly DMFearReturn returning;
        /// <summary>Which antiques have a quirk. Its own numbers: the seed also draws the map. Null: none do.</summary>
        readonly System.Random quirkDice;

        public DMAntiqueFiller(PLGGenerator generator, DMDreamTasks tasks, NetworkObject prefab, float liftKg, bool quirks, DMPlacedThings placed)
        {
            this.generator = generator;
            this.tasks = tasks;
            this.prefab = prefab;
            this.liftKg = liftKg;
            this.placed = placed;
            quirkDice = quirks ? new System.Random(generator.Seed ^ 0x9111) : null;
            returning = new DMFearReturn(PlaceAgain);
        }

        /// <summary>Every spot for a thing on the floor, in this dream's order: the first <see cref="Placed"/> have an antique.</summary>
        public List<PLGSpawnSlot> ItemSlots { get; private set; } = new List<PLGSpawnSlot>();
        /// <summary>Antiques that should be in the map, how many got a spot, and how many of those were already blocked.</summary>
        public int Expected { get; private set; }
        public int Placed { get; private set; }
        public int Blocked { get; private set; }
        /// <summary>How many are frightened.</summary>
        public int Scared { get; private set; }

        public void Dispose() => returning.Dispose();

        /// <summary>Now and then: what burst turns up again.</summary>
        public void Tick() => returning.Tick();

        /// <summary>On shuffled floor spots; the same random stream as the wardrobes and the map.</summary>
        public void Fill(DMValuableSet set, PLGRandomStream rng)
        {
            // Antiques: every piece the tasks ask for, the frightened ones, then the rest of the chapter's set, each once, on shuffled floor spots.
            ItemSlots = generator.GetSpawnSlots("Item");
            if (set == null)
            {
                Debug.LogError("[DreamMovers] this dream has no valuable set: no antiques to place");
            }
            List<DMValuableData> antiques = tasks.Pieces();
            int asked = antiques.Count;
            List<DMValuableData> others = set != null ? set.CopyItems().FindAll(item => !antiques.Contains(item)) : new List<DMValuableData>();
            Shuffle(ItemSlots, rng);
            Shuffle(others, rng);
            Scared = TakeScared(antiques, others, tasks.ScaredPieces(), liftKg);
            antiques.AddRange(others);
            // Every antique of the set should get a spot; fewer spots than antiques is a kit problem the tests report.
            Expected = antiques.Count;
            Blocked = 0;
            DMHomeRooms.Sort(ItemSlots, antiques, generator, DMGameState.Instance.Settings.homeRoomChance, new System.Random(generator.Seed ^ 0x4077));
            Placed = Mathf.Min(ItemSlots.Count, antiques.Count);
            for (int i = 0; i < Placed; ++i)
            {
                DMValuableData antique = antiques[i];
                Quaternion rotation = Quaternion.Euler(0f, rng.FRand() * 360f, 0f) * ItemSlots[i].Pose.rotation;
                Vector3 position = ItemSlots[i].Pose.position + Vector3.up * (antique.size.y * 0.5f + 0.01f);
                // Something already there (a wall, a wardrobe, another antique) would push the item off its spot.
                if (Physics.CheckBox(position, antique.size * 0.5f - Vector3.one * 0.01f, rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    ++Blocked;
                    Debug.LogWarning($"[DreamMovers] antique spot {i} ({position}) is already blocked");
                }
                Place(antique, position, rotation, i < asked, i >= asked && i < asked + Scared);
            }
            tasks.ScaredTotal = Mathf.Clamp(Placed - asked, 0, Scared);
            Debug.Log($"[DreamMovers] generated level (seed {generator.Seed}): {Placed} of {Expected} antiques ({asked} asked for, {Scared} frightened) on {ItemSlots.Count} spots " +
                $"({Blocked} spots blocked)");
        }

        void Place(DMValuableData antique, Vector3 position, Quaternion rotation, bool sturdy, bool scared)
        {
            NetworkObject item = Object.Instantiate(prefab, position, rotation);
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
            placed.Add(valuable, position);
            Physics.SyncTransforms();
        }

        /// <summary>The first few that one doll can lift go from the others to the antiques; the same again when there are not enough. How many.</summary>
        static int TakeScared(List<DMValuableData> antiques, List<DMValuableData> others, int wanted, float oneDollLifts)
        {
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
        void PlaceAgain(DMValuableData antique, Vector3 burstAt, DMFearSettings how)
        {
            int best = -1;
            float bestScore = float.MinValue;
            for (int i = 0; i < ItemSlots.Count; i++)
            {
                PLGSpawnSlot slot = ItemSlots[i];
                Vector3 spot = slot.Pose.position + Vector3.up * (antique.size.y * 0.5f + 0.01f);
                float far = Vector3.Distance(spot, burstAt);
                bool free = !Physics.CheckBox(spot, antique.size * 0.5f, slot.Pose.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                bool alone = DMDoll.All.TrueForAll(doll => Vector3.Distance(doll.transform.position, spot) > how.returnAwayFromDolls);
                // Any spot that will do, by chance; without one, the least bad.
                float score = (free ? 1000f : 0f) + (alone ? 100f : 0f) + (far >= how.returnDistance ? 100f + Random.value : far * 0.1f);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }
            if (best >= 0)
            {
                Pose pose = ItemSlots[best].Pose;
                Place(antique, pose.position + Vector3.up * (antique.size.y * 0.5f + 0.01f), pose.rotation, false, true);
                Debug.Log($"[DreamMovers] frightened {antique.displayName} is back, {Vector3.Distance(pose.position, burstAt):0} m from where it burst");
            }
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
