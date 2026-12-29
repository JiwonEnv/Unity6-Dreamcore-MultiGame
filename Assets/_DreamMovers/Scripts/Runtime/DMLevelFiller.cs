using System.Collections.Generic;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Fills a generated map (server): wardrobes, antiques, what the quest brings, and later the monsters. What goes where
    /// comes from the map's spawn slots and its seed, so the same seed gives the same dream. This one only says what comes and in
    /// which order; every kind of thing has a filler of its own.
    /// </summary>
    public sealed class DMLevelFiller : System.IDisposable
    {
        public struct Prefabs
        {
            public NetworkObject Valuable;
            public NetworkObject HidingSpot;
            public NetworkObject Butler;
            public NetworkObject BellHorse;
            public NetworkObject StainField;
            /// <summary>What one doll can lift (kg).</summary>
            public float LiftKg;
        }

        readonly PLGGenerator generator;
        readonly Prefabs prefabs;
        readonly DMDreamTasks tasks;
        readonly DMPlacedThings placed = new DMPlacedThings();
        readonly DMAntiqueFiller antiques;
        readonly DMStainFiller stains;
        readonly DMToolFiller tools;
        readonly DMMonsterFiller monsters;

        /// <param name="quest">Null when the dream was not picked on the quest board.</param>
        public DMLevelFiller(PLGGenerator generator, DMQuestData quest, DMDreamTasks tasks, Prefabs prefabs)
        {
            this.generator = generator;
            this.tasks = tasks;
            this.prefabs = prefabs;
            antiques = new DMAntiqueFiller(generator, tasks, prefabs.Valuable, prefabs.LiftKg, quest != null && quest.quirks, placed);
            stains = new DMStainFiller(generator, prefabs.StainField);
            tools = new DMToolFiller(generator, placed);
            monsters = new DMMonsterFiller(generator, quest, prefabs.Butler, prefabs.BellHorse);
        }

        public void Dispose() => antiques.Dispose();

        /// <summary>Antiques that should be in the map, and how many spawn spots were already blocked.</summary>
        public int ExpectedAntiques => antiques.Expected;
        public int BlockedAntiqueSpawns => antiques.Blocked;
        public int Wardrobes { get; private set; }

        /// <summary>Wardrobes on every hiding spot, antiques on shuffled floor spots, the stains to clean, then what the tasks need.</summary>
        public void PlaceThings(DMValuableSet set)
        {
            DMRoundSettings settings = DMGameState.Instance.Settings;
            PLGRandomStream rng = generator.MakeContentStream();
            PlaceWardrobes();
            antiques.Fill(set, rng);
            bool scared = antiques.Scared > 0;
            if (tasks.Has(DMObjectiveKind.Clean))
            {
                stains.Fill(antiques.ItemSlots, antiques.Placed);
            }
            else if (scared)
            {
                // Fear that bursts leaves stains, too.
                stains.Empty();
            }
            foreach (DMTaskTools needed in settings.taskTools)
            {
                if (needed.kind == DMObjectiveKind.Purify ? scared : tasks.Has(needed.kind))
                {
                    tools.BesideStarts(needed);
                }
                else if (needed.kind == DMObjectiveKind.Clean && scared)
                {
                    // A mop someone has along needs a place to get clean.
                    tools.BesideStarts(needed, tool => tool.GetComponent<DMCleanStation>() != null);
                }
            }
            tools.LyingAround(settings.foundTools, antiques.ItemSlots);
        }

        /// <summary>On every hiding spot.</summary>
        void PlaceWardrobes()
        {
            // Narrow ones for one doll, wide ones for two. Size is (width, height, depth) in m.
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
        }

        public void PlaceCosmetic(DMCosmeticPickup prefab, DMCosmetic cosmetic) => DMCosmeticFiller.Place(generator, antiques.ItemSlots, prefab, cosmetic);

        /// <summary>Once the navmesh is ready.</summary>
        public void SpawnMonsters() => monsters.Spawn();

        /// <summary>Now and then: what burst turns up again, and what fell out of the map goes back to its spot.</summary>
        public void BringBack()
        {
            antiques.Tick();
            placed.BringBack();
        }
    }
}
