using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// One thing a quest asks for before anyone may leave for it, or a piece of equipment before it can be bought. Drop any
    /// number of these into the quest's or the equipment's list. A new kind of condition is a new class; nothing else changes.
    /// </summary>
    public abstract class DMQuestCondition : ScriptableObject
    {
        public abstract bool IsMet(IDMQuestContext context);

        /// <summary>The line on the board, with where the players stand now.</summary>
        public abstract string Describe(IDMQuestContext context);

        /// <summary>Empty places in the list count as met.</summary>
        public static bool AllMet(IReadOnlyList<DMQuestCondition> conditions, IDMQuestContext context)
        {
            foreach (DMQuestCondition condition in conditions)
            {
                if (condition != null && !condition.IsMet(context))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
