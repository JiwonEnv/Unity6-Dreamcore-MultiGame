using System;
using System.Collections.Generic;
using System.Linq;
using ProcLevelGen;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Drive monsters off, by any means there is (<see cref="DMMonsterHealth"/>).</summary>
    [Serializable]
    public class DMDefeatObjective : DMObjective
    {
        [Tooltip("물리칠 몬스터 수 (최소, 최대). 이 꿈에 나오는 몬스터 수를 넘지 않게.")]
        [SerializeField] Vector2Int monsters = new Vector2Int(1, 1);

        public DMDefeatObjective() : base(0) { }

        /// <summary>The most it may ask for.</summary>
        public int Most => monsters.y;

        public override DMObjectiveKind Kind => DMObjectiveKind.Defeat;

        public override void Draw(PLGRandomStream random, DMValuableSet antiques, List<DMDreamTask> lines) =>
            lines.Add(new DMDreamTask(this, Mathf.Max(1, random.RandRange(monsters.x, monsters.y))));

        public override bool Measure(DMDreamTask line, in DMObjectiveContext context, out DMObjectiveProgress progress)
        {
            // Never more than there are: a layout may have no place for one of them.
            int target = Mathf.Min(line.AmountFor(context.Players), context.MonstersTotal);
            progress = new DMObjectiveProgress { Kind = Kind, Current = Mathf.Min(context.MonstersDefeated, target), Target = target };
            return target > 0;
        }

        public override string Describe(IEnumerable<DMDreamTask> lines, int players) => DMText.With($"퇴치: 몬스터 {lines.First().AmountFor(players)}마리");
    }
}
