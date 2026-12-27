using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ProcLevelGen;
using UnityEngine;
using UnityEngine.AI;

namespace DreamMovers
{
    /// <summary>
    /// What has to hold in a freshly made map before anybody touches it (<see cref="DMEndurance"/>): nothing is pushed off its
    /// spot, cracked or half in a wall, everything the tasks need, every wardrobe and every room can be walked to, and the monsters
    /// can get to every room of theirs. Says what is wrong through the function it is given.
    /// </summary>
    public class DMMapCheck
    {
        const float Arm = 1.5f;
        /// <summary>Things drop a little and settle; further than this (m) something pushed them.</summary>
        const float Settles = 0.3f;
        const float SettleSeconds = 1.5f;

        readonly Action<string> fail;
        /// <summary>Ways looked for, so the log shows that there was something to check.</summary>
        int ways;

        public DMMapCheck(Action<string> fail) => this.fail = fail;

        static DMGameState State => DMGameState.Instance;
        static PLGGenerator Map => DMGameMode.Instance.Generator;

        /// <summary>Monsters stand still while it looks.</summary>
        public IEnumerator Run()
        {
            List<DMMonster> awake = DMMonster.All.Where(m => !m.ThinkPaused).ToList();
            awake.ForEach(m => m.ThinkPaused = true);
            Dictionary<DMValuable, Vector3> before = DMValuable.All.ToDictionary(v => v, v => v.transform.position);
            CheckReach();
            CheckRooms();
            yield return new WaitForSeconds(SettleSeconds);
            CheckSettled(before);
            Debug.Log($"[DMEndure] map: {ways} ways, {before.Count} things looked at");
            awake.Where(m => m != null).ToList().ForEach(m => m.ThinkPaused = false);
        }

        void CheckSettled(Dictionary<DMValuable, Vector3> before)
        {
            if (DMGameMode.Instance.BlockedAntiqueSpawns > 0)
            {
                fail($"{DMGameMode.Instance.BlockedAntiqueSpawns} antiques put where something was already");
            }
            foreach ((DMValuable item, Vector3 at) in before)
            {
                if (item == null || !item.IsSpawned)
                {
                    fail($"something at {at} was gone before anybody touched it");
                    continue;
                }
                Vector3 moved = item.transform.position - at;
                moved.y = 0f;
                // Tools begin in the air and lean over; only antiques lie exactly on their spots.
                if (!(item is IDMHandTool) && moved.magnitude > Settles)
                {
                    fail($"{item.Title} was pushed {moved.magnitude:0.00} m off its spot {at}");
                }
                if (item.Cracks > 0)
                {
                    fail($"{item.Title} at {at} cracked by itself");
                }
            }
        }

        /// <summary>A way on foot from the start to within an arm of everything there is to do or to hide in.</summary>
        void CheckReach()
        {
            Vector3 start = DMDoll.Local.transform.position;
            foreach (DMObjectiveProgress line in State.Objectives)
            {
                if (line.Target <= 0)
                {
                    fail($"nothing to do for '{line.Label}'");
                }
            }
            foreach (DMValuable item in DMValuable.All)
            {
                CheckWay(start, item.transform.position, item.Title, NavMesh.AllAreas);
            }
            DMStainField stains = DMStainField.Instance;
            for (int i = 0; stains != null && i < stains.Count; i++)
            {
                CheckWay(start, stains[i].Position, $"stain {i}", NavMesh.AllAreas);
            }
            foreach (DMHidingSpot spot in DMHidingSpot.All)
            {
                CheckWay(start, spot.transform.position + spot.transform.forward * (spot.Size.z * 0.5f + 0.5f), spot.name, NavMesh.AllAreas);
            }
        }

        /// <summary>Every room can be walked to from the start, and by every monster from where it stands (not into safe zones).</summary>
        void CheckRooms()
        {
            for (int i = 0; i < Map.Layout.Modules.Count; i++)
            {
                PLGPlacedModule module = Map.Layout.Modules[i];
                PLGRole role = Map.Modules[module.Def].Role;
                if (module.Removed || (role != PLGRole.Room && role != PLGRole.Hub && role != PLGRole.End))
                {
                    continue;
                }
                Vector3 middle = Map.GetModulePose(i).position;
                CheckWay(DMDoll.Local.transform.position, middle, $"room {i}", NavMesh.AllAreas);
                foreach (DMMonster monster in DMMonster.All)
                {
                    CheckWay(monster.transform.position, middle, $"room {i} for {monster.DisplayName}", monster.AreaMask);
                }
            }
        }

        void CheckWay(Vector3 start, Vector3 goal, string what, int areas)
        {
            ways++;
            var way = new NavMeshPath();
            if (!NavMesh.SamplePosition(start, out NavMeshHit from, Arm, areas) || !NavMesh.SamplePosition(goal, out NavMeshHit to, Arm, areas)
                || !NavMesh.CalculatePath(from.position, to.position, areas, way) || way.status != NavMeshPathStatus.PathComplete)
            {
                fail($"no way to {what} at {goal}");
            }
        }
    }
}
