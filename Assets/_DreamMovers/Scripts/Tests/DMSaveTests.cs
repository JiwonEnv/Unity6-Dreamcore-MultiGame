using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DreamMovers.Tests
{
    /// <summary>Files that are old, new, cut off, empty or gone: <see cref="DMSafeFile"/> never loses what can be kept.</summary>
    public class DMSaveTests
    {
        /// <summary>Its first version counted in tens.</summary>
        [Serializable]
        class Purse : DMSave
        {
            public int coins;
            public string owner = "nobody";
            public override int NewestVersion => 2;
            protected override void UpgradeFrom(int old) => coins *= old == 1 ? 10 : 1;
        }

        string folder;
        string path;

        [SetUp]
        public void MakeFolder()
        {
            folder = Path.Combine(Application.temporaryCachePath, $"dm_saves_{Guid.NewGuid():N}");
            Directory.CreateDirectory(folder);
            path = Path.Combine(folder, "purse.json");
            while (DMSafeFile.TakeNotice(out _))
            {
            }
        }

        [TearDown]
        public void RemoveFolder() => Directory.Delete(folder, true);

        Purse Load() => DMSafeFile.Load<Purse>(path, "주머니");

        void Write(int coins) => DMSafeFile.Write(path, new Purse { coins = coins }, "주머니");

        [Test]
        public void ComesBackAsItWasWritten()
        {
            Assert.AreEqual(0, Load().coins, "no file, a new one");
            Write(7);
            Assert.AreEqual(7, Load().coins);
            Assert.IsFalse(File.Exists(path + ".new"));
            Assert.IsFalse(DMSafeFile.TakeNotice(out _), "nothing to tell");
        }

        [Test]
        public void AnOldOneIsBroughtUpToDate()
        {
            File.WriteAllText(path, "{ \"version\": 1, \"coins\": 3 }");
            Purse old = Load();
            Assert.AreEqual(30, old.coins);
            Assert.AreEqual(2, old.version);
            Assert.AreEqual("nobody", old.owner, "a field it did not have yet");
        }

        [TestCase("{ \"version\": 2, \"coins\": 5", TestName = "CutOff")]
        [TestCase("", TestName = "Empty")]
        [TestCase("\0\0\0\0\0\0", TestName = "OnlyZeros")]
        [TestCase("{ \"version\": 3, \"coins\": 5 }", TestName = "FromANewerGame")]
        public void TheOneBeforeTakesTheirPlace(string broken)
        {
            Write(1);
            Write(2);
            File.WriteAllText(path, broken);
            LogAssert.Expect(LogType.Warning, new Regex("could not be read"));
            LogAssert.Expect(LogType.Warning, new Regex("the one before"));
            Assert.AreEqual(1, Load().coins);
            Assert.IsTrue(DMSafeFile.TakeNotice(out string notice));
            StringAssert.Contains("되돌렸습니다", notice);
            string[] kept = Directory.GetFiles(folder, "purse.json.*.bak");
            Assert.AreEqual(1, kept.Length, "the unreadable one is kept");
            Assert.AreEqual(broken, File.ReadAllText(kept[0]));
            Write(9);
            Assert.AreEqual(9, Load().coins, "and saving goes on");
        }

        [Test]
        public void WithoutOneBeforeItStartsNew()
        {
            File.WriteAllText(path, "{ nothing");
            LogAssert.Expect(LogType.Warning, new Regex("could not be read"));
            Assert.AreEqual(0, Load().coins);
            Assert.IsTrue(DMSafeFile.TakeNotice(out string notice));
            StringAssert.Contains("새로 시작", notice);
        }

        [Test]
        public void ADiskThatRefusesIsToldOnce()
        {
            // A folder in the file's place cannot be written over.
            Directory.CreateDirectory(path);
            LogAssert.Expect(LogType.Warning, new Regex("could not be saved"));
            LogAssert.Expect(LogType.Warning, new Regex("could not be saved"));
            Write(1);
            Write(2);
            Assert.IsTrue(DMSafeFile.TakeNotice(out _));
            Assert.IsFalse(DMSafeFile.TakeNotice(out _));
        }
    }
}
