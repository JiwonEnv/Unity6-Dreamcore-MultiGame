using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// One thing a quest asks for before anyone may leave for it. Drop any number of these into a quest's list. A new kind
    /// of condition is a new class; board and quests stay the same.
    /// </summary>
    public abstract class DMQuestCondition : ScriptableObject
    {
        public abstract bool IsMet(IDMQuestContext context);

        /// <summary>The line on the board, with where the players stand now.</summary>
        public abstract string Describe(IDMQuestContext context);
    }
}
