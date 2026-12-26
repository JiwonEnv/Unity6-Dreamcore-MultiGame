using System;
using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>What one player went through with one monster. There is one as soon as they have met it.</summary>
    [Serializable]
    public class DMMonsterRecord
    {
        /// <summary>The page's asset name.</summary>
        public string page;
        /// <summary>Met, but its page was not opened yet.</summary>
        public bool fresh = true;
        public int caught;
        public int drivenOff;
        /// <summary>What gave them away, each once, in the order it happened.</summary>
        public List<DMCaughtWhy> reasons = new List<DMCaughtWhy>();
    }
}
