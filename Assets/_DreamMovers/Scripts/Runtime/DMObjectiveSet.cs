using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The tasks of one dream, set on that dream's <see cref="DMGameMode"/> (one dream = one map = one scene).
    /// Each kind has its own field so its settings show plainly in the inspector; turn a kind off for a dream that does
    /// not have it. The round is won when every active task is complete.
    /// </summary>
    [Serializable]
    public class DMObjectiveSet
    {
        [SerializeField] DMCarryObjective carry = new DMCarryObjective();
        [SerializeField] DMCleanObjective clean = new DMCleanObjective();

        /// <summary>The carrying task, or null when this dream has none.</summary>
        public DMCarryObjective Carry => carry != null && carry.Active ? carry : null;

        /// <summary>The active tasks, in the order the HUD lists them.</summary>
        public void GetActive(List<DMObjective> result)
        {
            result.Clear();
            Add(result, carry);
            Add(result, clean);
        }

        static void Add(List<DMObjective> result, DMObjective objective)
        {
            if (objective != null && objective.Active)
            {
                result.Add(objective);
            }
        }
    }
}
