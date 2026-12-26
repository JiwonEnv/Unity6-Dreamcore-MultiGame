using NUnit.Framework;
using UnityEngine;

namespace DreamMovers.Tests
{
    /// <summary>The table of texts and the words that go through it.</summary>
    public class DMTextTests
    {
        const string Csv = "\uFEFFko,en,where\r\n닫기,Close,a.cs\r\n\"금 {0}/{1}\",\"{1} cracks, {0} now\",b.cs\r\n가진 돈 {0:N0},Money {0:N0},b.cs\r\n촛대 집사,Butler,\r\n"
            + "\"{0}: 다 썼다\",\"{0}: \"\"used\"\"\",\r\n\"둘\n줄\",Two,\r\n빈 칸,,\r\n망가진 {0},Broken {1},\r\n";

        [TearDown]
        public void BackToKorean() => DMText.Use(null);

        [Test]
        public void KoreanStaysAsItIsWritten()
        {
            int cracks = 1;
            Assert.AreEqual("닫기", DMText.Of("닫기"));
            Assert.AreEqual("금 1/3", DMText.With($"금 {cracks}/{3}"));
            Assert.AreEqual($"가진 돈 {1234:N0}", DMText.With($"가진 돈 {1234:N0}"));
            Assert.AreEqual("닫기", DMText.Key("닫기"));
            Assert.AreEqual($"가진 돈 {1234:N0}", DMText.Of(DMText.Pack($"가진 돈 {1234:N0}")), "sent and read again");
            Assert.AreEqual("촛대 집사: 다 썼다", DMText.Of(DMText.Pack($"{"촛대 집사"}: 다 썼다")));
            Assert.AreEqual("", DMText.Of(""));
            Assert.IsNull(DMText.Of(null));
        }

        [Test]
        public void AnotherLanguageComesFromTheTable()
        {
            DMText.Use(DMTextTable.Read(Csv, "en"));
            Assert.AreEqual("Close", DMText.Of("닫기"));
            Assert.AreEqual("3 cracks, 1 now", DMText.With($"금 {1}/{3}"), "values in another order");
            Assert.AreEqual("Butler: \"used\"", DMText.With($"{"촛대 집사"}: 다 썼다"), "a name among the values");
            Assert.AreEqual("Butler: \"used\"", DMText.Of(DMText.Pack($"{"촛대 집사"}: 다 썼다")), "sent in Korean, read in English");
            Assert.AreEqual($"Money {1234:N0}", DMText.Of(DMText.Pack($"가진 돈 {1234:N0}")));
            Assert.AreEqual("Two", DMText.Of("둘\n줄"), "over two lines");
            Assert.AreEqual("빈 칸", DMText.Of("빈 칸"), "not translated yet: Korean");
            Assert.AreEqual("없는 글", DMText.Of("없는 글"));
            Assert.AreEqual("망가진 7", DMText.With($"망가진 {7}"), "a broken translation");
        }

        [Test]
        public void TheTestLanguageLeavesNoKorean()
        {
            DMText.Use(DMTextTable.Pretend(Csv));
            string words = DMText.With($"금 {1}/{3}");
            StringAssert.IsMatch("^[a-z]+ 1/3$", words);
            Assert.AreEqual("없는 글", DMText.Of("없는 글"), "what is not in the table shows");
        }

        [Test]
        public void ATableSurvivesWritingAndReading()
        {
            var rows = DMCsv.Read(Csv);
            var again = DMCsv.Read(DMCsv.Write(rows));
            Assert.AreEqual(rows.Count, again.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                CollectionAssert.AreEqual(rows[i], again[i]);
            }
        }

        [Test]
        public void OnlyLanguagesThatAreReadyCanBeChosen()
        {
            var all = ScriptableObject.CreateInstance<DMLanguages>();
            Assert.AreEqual(1, all.Ready.Count);
            Assert.AreEqual("ko", all.Fit("en"));
            all.Find("en").ready = true;
            Assert.AreEqual("en", all.Fit("en"));
            Assert.AreEqual("ko", all.Fit("xx"));
            Object.DestroyImmediate(all);
        }
    }
}
