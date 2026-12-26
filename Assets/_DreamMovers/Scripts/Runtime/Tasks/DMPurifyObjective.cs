using System;
using System.Collections.Generic;
using System.Linq;
using ProcLevelGen;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Calm the frightened antiques of the dream (<see cref="DMFear"/>).</summary>
    [Serializable]
    public class DMPurifyObjective : DMObjective
    {
        [Tooltip("정화할 물건 수 (최소, 최대). 혼자일 때 기준.")]
        [SerializeField] Vector2Int things = new Vector2Int(1, 1);
        [Tooltip("한 명 늘 때마다 더하는 개수. 0.34 = 네 명이면 하나 더.")]
        [SerializeField, Range(0f, 2f)] float thingsPerExtraPlayer = 0.34f;

        public DMPurifyObjective() : base(0) { }

        public override DMObjectiveKind Kind => DMObjectiveKind.Purify;

        public override void Draw(PLGRandomStream random, DMValuableSet antiques, List<DMDreamTask> lines) =>
            lines.Add(new DMDreamTask(this, Mathf.Max(1, random.RandRange(things.x, things.y)), thingsPerExtraPlayer));

        public override bool Measure(DMDreamTask line, in DMObjectiveContext context, out DMObjectiveProgress progress)
        {
            // Never more than were put into the dream; one that broke comes back.
            int target = Mathf.Min(line.AmountFor(context.Players), context.ScaredTotal);
            progress = new DMObjectiveProgress { Kind = Kind, Current = Mathf.Min(context.Purified, target), Target = target };
            return target > 0;
        }

        public override string Describe(IEnumerable<DMDreamTask> lines, int players) => DMText.With($"정화: 겁먹은 물건 {lines.First().AmountFor(players)}개");
    }
}
