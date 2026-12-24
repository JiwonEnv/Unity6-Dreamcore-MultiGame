using System;
using System.Collections.Generic;
using ProcLevelGen;

namespace DreamMovers
{
    /// <summary>The place kept for purifying (정화). How it is played is not decided yet, so it is never drawn (GDD 2.5).</summary>
    [Serializable]
    public class DMPurifyObjective : DMObjective
    {
        public DMPurifyObjective() : base(0) { }

        public override DMObjectiveKind Kind => DMObjectiveKind.Purify;
        public override bool IsMade => false;

        public override void Draw(PLGRandomStream random, DMValuableSet antiques, List<DMDreamTask> lines) { }

        public override string Describe(IEnumerable<DMDreamTask> lines, int players) => "정화";
    }
}
