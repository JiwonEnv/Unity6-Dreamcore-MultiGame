using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// How many dreams it takes to build up the workshop with the numbers as they are now: many runs on paper
    /// (<see cref="GrowthRun"/>) for each crew. Menu Dream Movers > 공방 성장 속도 재기; the project check reads the same.
    /// </summary>
    public class GrowthPace
    {
        const int Runs = 400;

        public readonly GrowthCrew Crew;
        readonly List<GrowthRun> runs = new List<GrowthRun>();

        public GrowthPace(DMWorkshopRules rules, GrowthCrew crew, float maxLiftKg)
        {
            Crew = crew;
            for (int seed = 1; seed <= Runs; seed++)
            {
                runs.Add(new GrowthRun(rules, crew, maxLiftKg, seed));
            }
        }

        /// <summary>After this many dreams half of the runs have everything.</summary>
        public int Dreams => At(runs.Select(run => run.Dreams), 0.5f);
        public bool TooFast => Dreams < Crew.Least;
        public bool TooSlow => Dreams > Crew.Most;

        /// <summary>One line for the console: when each level is built, and all of them.</summary>
        public string Describe()
        {
            var text = new StringBuilder($"{Crew.Name}: 모두 갖추기까지 꿈 {Dreams}번 (빠르면 {At(runs.Select(r => r.Dreams), 0.1f)}, 느리면 {At(runs.Select(r => r.Dreams), 0.9f)}, 바라는 만큼 {Crew.Least}~{Crew.Most})");
            foreach (var step in runs.SelectMany(run => run.Built).GroupBy(b => (b.Facility, b.Level)).OrderBy(g => g.Average(b => b.Dream)))
            {
                text.Append($" · {step.Key.Facility.displayName} {step.Key.Level}단계 {At(step.Select(b => b.Dream), 0.5f)}번째");
            }
            return text.ToString();
        }

        static int At(IEnumerable<int> numbers, float part)
        {
            List<int> sorted = numbers.OrderBy(n => n).ToList();
            return sorted[Mathf.Min(sorted.Count - 1, Mathf.FloorToInt(sorted.Count * part))];
        }

        /// <summary>For every crew, with the numbers in the project's assets.</summary>
        public static List<GrowthPace> All()
        {
            float maxLiftKg = First<DMGrabSettings>().maxLiftKg;
            DMWorkshopRules rules = First<DMWorkshopRules>();
            return GrowthCrew.All.Select(crew => new GrowthPace(rules, crew, maxLiftKg)).ToList();
        }

        static T First<T>() where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { ProjectFolders.Root }).First()));

        [MenuItem("Dream Movers/공방 성장 속도 재기", priority = 61)]
        public static void Tell()
        {
            foreach (GrowthPace pace in All())
            {
                Debug.Log($"[GrowthPace] {pace.Describe()}");
            }
        }
    }
}
