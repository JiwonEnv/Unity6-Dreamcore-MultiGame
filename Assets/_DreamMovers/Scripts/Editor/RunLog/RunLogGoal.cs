using System;
using System.Collections.Generic;

namespace DreamMovers.Editor
{
    /// <summary>One number the monsters are tuned by: how it is counted over many runs, and where it should be.</summary>
    public class RunLogGoal
    {
        public readonly string Name;
        public readonly float Least;
        public readonly float Most;
        /// <summary>What to change when it is too low, and when it is too high.</summary>
        readonly string tooLow;
        readonly string tooHigh;
        readonly bool percent;
        readonly Func<IReadOnlyList<RunLogRow>, float?> count;

        /// <summary>The goals decided for the game (Notion, 구현 17, 12.4). Another one is another line.</summary>
        public static readonly RunLogGoal[] All =
        {
            new RunLogGoal("판마다 의심받은 횟수", 3f, float.PositiveInfinity, false, "몬스터가 둔하거나 멀리 있다: DMAwareness_Butler의 spotSeconds를 낮춘다", "", rows => Average(rows, "suspected")),
            new RunLogGoal("판마다 들켜서 쫓긴 횟수", 1f, 3f, false, "DMAwareness_Butler의 spotSeconds를 낮춘다", "DMAwareness_Butler의 spotSeconds를 올린다", rows => Average(rows, "chases")),
            new RunLogGoal("쫓기다 벗어난 비율", 0.5f, 0.7f, true, "DMMonster_CandleButler의 추격 속도를 낮춘다", "DMSearch_Butler의 찾는 시간을 늘린다", rows => 1f - Part(rows, "chaseCatches", "chases")),
            new RunLogGoal("돌진에 잡힌 비율", 0f, 0.3f, true, "", "DMAbility_BellHorseCharge의 예고를 늘린다", rows => Part(rows, "chargeCatches", "charges")),
            new RunLogGoal("판에서 쫓긴 시간", 0.2f, 0.35f, true, "심심하다: 들키는 횟수부터 늘린다", "지친다: 집사가 쉬는 시간을 늘린다", rows => Average(rows, "chasedPart")),
        };

        RunLogGoal(string name, float least, float most, bool percent, string tooLow, string tooHigh, Func<IReadOnlyList<RunLogRow>, float?> count)
        {
            Name = name;
            Least = least;
            Most = most;
            this.tooLow = tooLow;
            this.tooHigh = tooHigh;
            this.percent = percent;
            this.count = count;
        }

        /// <summary>Null when the runs say nothing about it (nobody was ever chased).</summary>
        public float? Of(IReadOnlyList<RunLogRow> rows) => count(rows);

        public string Verdict(float value) => value < Least ? tooLow : value > Most ? tooHigh : "알맞음";

        public string Wanted => float.IsPositiveInfinity(Most) ? $"{Show(Least)} 이상" : $"{Show(Least)} ~ {Show(Most)}";

        public string Show(float value) => percent ? $"{value * 100f:0}%" : $"{value:0.#}";

        static float? Average(IReadOnlyList<RunLogRow> rows, string column) => rows.Count > 0 ? Sum(rows, column) / rows.Count : (float?)null;

        static float? Part(IReadOnlyList<RunLogRow> rows, string column, string of)
        {
            float all = Sum(rows, of);
            return all > 0f ? Sum(rows, column) / all : (float?)null;
        }

        static float Sum(IReadOnlyList<RunLogRow> rows, string column)
        {
            float sum = 0f;
            foreach (RunLogRow row in rows)
            {
                sum += row.Number(column);
            }
            return sum;
        }
    }
}
