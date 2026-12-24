using System;
using System.Collections.Generic;
using ProcLevelGen;

namespace DreamMovers
{
    /// <summary>The place kept for driving monsters off (퇴치). How it is played is not decided yet, so it is never drawn (GDD 2.5).</summary>
    [Serializable]
    public class DMDefeatObjective : DMObjective
    {
        public DMDefeatObjective() : base(0) { }

        public override DMObjectiveKind Kind => DMObjectiveKind.Defeat;
        public override bool IsMade => false;

        public override void Draw(PLGRandomStream random, DMValuableSet antiques, List<DMDreamTask> lines) { }

        public override string Describe(IEnumerable<DMDreamTask> lines, int players) => "퇴치";
    }
}
