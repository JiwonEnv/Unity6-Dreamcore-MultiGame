#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace DreamMovers.Tests
{
    /// <summary>The task lists every quest can draw, over many seeds.</summary>
    public class DMTaskDrawTests
    {
        const int Seeds = 300;
        /// <summary>Spots for antiques on a generated map.</summary>
        const int Spots = 24;

        static List<DMQuestData> Quests() => AssetDatabase.FindAssets("t:DMQuestData")
            .Select(guid => AssetDatabase.LoadAssetAtPath<DMQuestData>(AssetDatabase.GUIDToAssetPath(guid))).ToList();

        static string Text(List<DMDreamTask> tasks, int players) =>
            string.Join(" / ", tasks.GroupBy(task => task.Objective).Select(kind => kind.Key.Describe(kind, players)));

        [Test]
        public void EveryListCanBeDone()
        {
            Assert.AreEqual(6, Quests().Count);
            foreach (DMQuestData quest in Quests())
            {
                for (int seed = 0; seed < Seeds; seed++)
                {
                    List<DMDreamTask> tasks = quest.DrawTasks(seed * 7919);
                    string what = $"{quest.name}, seed {seed * 7919}: {Text(tasks, 1)}";
                    int kinds = tasks.Select(task => task.Objective.Kind).Distinct().Count();
                    Assert.That(kinds, Is.InRange(2, 4), what);
                    Assert.IsTrue(tasks.All(task => task.Objective.IsMade), what);
                    List<DMDreamTask> carry = tasks.Where(task => task.Item != null).ToList();
                    Assert.AreEqual(carry.Count, carry.Select(task => task.Item).Distinct().Count(), what);
                    Assert.IsTrue(carry.All(task => quest.valuables.Items.Contains(task.Item)), what);
                    // Alone, nobody may be asked for what takes two; a quest for two says so in its conditions.
                    float strength = 20f * (quest.conditions.Any(condition => condition is DMPlayerCountCondition) ? 2 : 1);
                    Assert.IsTrue(carry.All(task => task.Item.massKg <= strength), what);
                    for (int players = 1; players <= 4; players++)
                    {
                        Assert.IsTrue(tasks.All(task => task.AmountFor(players) >= 1), what);
                        Assert.LessOrEqual(carry.Sum(task => task.AmountFor(players)), Spots, what);
                    }
                    Assert.IsTrue(carry.Count == 0 || carry.Sum(task => task.AmountFor(4)) > carry.Sum(task => task.AmountFor(1)), "more hands, more to do: " + what);
                }
            }
        }

        [Test]
        public void TheSameSeedGivesTheSameListAndOthersDiffer()
        {
            foreach (DMQuestData quest in Quests())
            {
                var seen = new HashSet<string>();
                for (int seed = 0; seed < Seeds; seed++)
                {
                    string list = Text(quest.DrawTasks(seed * 7919), 2);
                    Assert.AreEqual(list, Text(quest.DrawTasks(seed * 7919), 2));
                    seen.Add(list);
                }
                UnityEngine.Debug.Log($"[DMTest] {quest.name}: {seen.Count} lists from {Seeds} seeds, e.g. {string.Join(" | ", seen.Take(3))}");
                Assert.Greater(seen.Count, 10, quest.name);
            }
        }
    }
}
#endif
