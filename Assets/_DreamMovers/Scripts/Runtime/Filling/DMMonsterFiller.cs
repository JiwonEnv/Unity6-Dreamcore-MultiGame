using System.Collections.Generic;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The monsters of a dream and where they start.</summary>
    public sealed class DMMonsterFiller
    {
        /// <summary>The butler starts in the chapel (GDD 6.3), or the deepest room if this layout has none.</summary>
        const string ButlerTheme = "Chapel";

        readonly PLGGenerator generator;
        /// <summary>Null when the dream was not picked on the quest board.</summary>
        readonly DMQuestData quest;
        readonly NetworkObject butlerPrefab;
        readonly NetworkObject bellHorsePrefab;

        public DMMonsterFiller(PLGGenerator generator, DMQuestData quest, NetworkObject butlerPrefab, NetworkObject bellHorsePrefab)
        {
            this.generator = generator;
            this.quest = quest;
            this.butlerPrefab = butlerPrefab;
            this.bellHorsePrefab = bellHorsePrefab;
        }

        /// <summary>Once the navmesh is ready: the bell horse on its post, the butler on its round.</summary>
        public void Spawn()
        {
            // Bell horse waits on the hub's post.
            List<PLGSpawnSlot> posts = generator.GetSpawnSlots("Guard");
            bool horse = posts.Count > 0 && (quest == null || quest.bellHorse);
            if (horse)
            {
                Object.Instantiate(bellHorsePrefab, posts[0].Pose.position, posts[0].Pose.rotation).Spawn(true);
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
                NetworkObject butler = Object.Instantiate(butlerPrefab, patrol[0], Quaternion.identity);
                butler.GetComponent<DMButler>().SetPatrolPoints(patrol);
                butler.Spawn(true);
            }
            Debug.Log($"[DreamMovers] generated level monsters: horse {(horse ? "yes" : "no")}, butler patrols {(butlerWalks ? route.Count : 0)} rooms");
        }
    }
}
