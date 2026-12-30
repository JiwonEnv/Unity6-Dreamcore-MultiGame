using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DreamMovers.Tests
{
    /// <summary>What an antique's worth is called, and whether it is told in a dream.</summary>
    public class DMWorthTests
    {
        static DMWorthSettings Settings => AssetDatabase.LoadAssetAtPath<DMWorkshopRules>("Assets/_DreamMovers/Data/Workshop/DMWorkshopRules_Default.asset").worth;

        [Test]
        public void HiddenInADreamUntilTheMerchantTellsIt() => Assert.AreEqual(DMWorthShown.Hidden, Settings.inDream);

        [Test]
        public void EveryAntiqueHasAGradeAndEveryGradeAnAntique()
        {
            DMWorthSettings worth = Settings;
            int[] values = AssetDatabase.FindAssets("t:DMValuableData").Select(guid => AssetDatabase.LoadAssetAtPath<DMValuableData>(AssetDatabase.GUIDToAssetPath(guid)))
                .Select(data => data.value).Where(value => value > 0).ToArray();
            foreach (DMWorthGrade grade in worth.grades)
            {
                Assert.IsTrue(values.Any(value => worth.GradeOf(value) == grade), $"{grade.name}: nothing is of this grade");
            }
            Assert.IsFalse(values.Any(value => worth.GradeOf(value) == null));
        }

        [Test]
        public void GradesBeginWhereTheySay()
        {
            var worth = ScriptableObject.CreateInstance<DMWorthSettings>();
            worth.grades.Add(new DMWorthGrade { name = "high", from = 100 });
            worth.grades.Add(new DMWorthGrade { name = "low", from = 10 });
            Assert.IsNull(worth.GradeOf(9));
            Assert.AreEqual("low", worth.GradeOf(99).name);
            Assert.AreEqual("high", worth.GradeOf(100).name, "in whatever order they are listed");
            Object.DestroyImmediate(worth);
        }
    }
}
