using System;
using System.Collections.Generic;
using System.Linq;
using ProcLevelGen;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Bring certain antiques to the music box: a few kinds, some pieces of each. One line per antique.</summary>
    [Serializable]
    public class DMCarryObjective : DMObjective
    {
        [Tooltip("서로 다른 물건 몇 가지 (최소, 최대).")]
        [SerializeField] Vector2Int kinds = new Vector2Int(2, 2);
        [Tooltip("물건마다 몇 개 (최소, 최대). 혼자일 때 기준.")]
        [SerializeField] Vector2Int pieces = new Vector2Int(1, 1);
        [Tooltip("한 명 늘 때마다 물건마다 더하는 개수. 0.34 = 네 명이면 하나씩 더.")]
        [SerializeField, Range(0f, 2f)] float piecesPerExtraPlayer = 0.34f;
        [Tooltip("고를 물건의 무게(kg, 최소와 최대). 한 명이 드는 힘은 20kg.")]
        [SerializeField] Vector2 massKg = new Vector2(0f, 20f);

        public DMCarryObjective() : base(1) { }

        public override DMObjectiveKind Kind => DMObjectiveKind.Carry;

        List<DMValuableData> Choices(DMValuableSet antiques) => antiques == null ? new List<DMValuableData>()
            : antiques.CopyItems().Where(item => item.massKg >= massKg.x && item.massKg <= massKg.y).Distinct().ToList();

        public override bool CanBeDrawn(DMValuableSet antiques) => base.CanBeDrawn(antiques) && Choices(antiques).Count > 0;

        public override void Draw(PLGRandomStream random, DMValuableSet antiques, List<DMDreamTask> lines)
        {
            List<DMValuableData> choices = Choices(antiques);
            for (int left = random.RandRange(kinds.x, kinds.y); left > 0 && choices.Count > 0; left--)
            {
                int index = random.RandRange(0, choices.Count - 1);
                lines.Add(new DMDreamTask(this, Mathf.Max(1, random.RandRange(pieces.x, pieces.y)), piecesPerExtraPlayer, choices[index]));
                choices.RemoveAt(index);
            }
        }

        public override bool Measure(DMDreamTask line, in DMObjectiveContext context, out DMObjectiveProgress progress)
        {
            int target = line.AmountFor(context.Players);
            progress = new DMObjectiveProgress
            {
                Kind = Kind,
                Name = line.Item.displayName,
                Current = Mathf.Min(context.Delivered(line.Item), target),
                Target = target
            };
            // Friends left and it is too heavy for the rest: it is not asked for any more.
            return line.Item.massKg <= context.LiftKg || progress.IsComplete;
        }

        public override string Describe(IEnumerable<DMDreamTask> lines, int players) =>
            DMText.With($"나르기: {string.Join(", ", lines.Select(line => DMText.With($"{line.Item.displayName} {line.AmountFor(players)}개")))}");
    }
}
