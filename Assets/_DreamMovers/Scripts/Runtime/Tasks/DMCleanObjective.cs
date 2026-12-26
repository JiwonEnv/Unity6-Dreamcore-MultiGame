using System;
using System.Collections.Generic;
using System.Linq;
using ProcLevelGen;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Wipe away a share of the dream's stains (<see cref="DMStainField"/>).</summary>
    [Serializable]
    public class DMCleanObjective : DMObjective
    {
        const int Step = 5;

        [Tooltip("지워야 하는 얼룩의 비율(%, 최소와 최대). 5% 단위로 뽑는다.")]
        [SerializeField] Vector2Int percent = new Vector2Int(50, 80);

        public DMCleanObjective() : base(0) { }

        public override DMObjectiveKind Kind => DMObjectiveKind.Clean;

        public override void Draw(PLGRandomStream random, DMValuableSet antiques, List<DMDreamTask> lines) =>
            lines.Add(new DMDreamTask(this, Mathf.Clamp(random.RandRange(percent.x / Step, percent.y / Step) * Step, 1, 100)));

        public override bool Measure(DMDreamTask line, in DMObjectiveContext context, out DMObjectiveProgress progress)
        {
            progress = new DMObjectiveProgress
            {
                Kind = Kind,
                Current = context.StainsCleaned,
                // No stains yet: no target, and a task without a target is never complete.
                Target = context.StainsTotal > 0 ? Mathf.Max(1, Mathf.CeilToInt(context.StainsTotal * line.AmountFor(context.Players) / 100f)) : 0
            };
            return true;
        }

        public override string Describe(IEnumerable<DMDreamTask> lines, int players) => DMText.With($"청소: 얼룩 {lines.First().AmountFor(players)}% 지우기");
    }
}
