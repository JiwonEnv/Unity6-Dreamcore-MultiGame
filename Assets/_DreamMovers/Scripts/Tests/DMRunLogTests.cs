#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DreamMovers.Tests
{
    /// <summary>A run written down: its numbers, its files, and what is noticed in a real dream. Files go to a temporary folder.</summary>
    public class DMRunLogTests
    {
        string folder;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Application.temporaryCachePath, $"dm_runs_{Guid.NewGuid():N}");
            DMRunFile.FolderOverride = folder;
        }

        [TearDown]
        public void TearDown()
        {
            DMRunFile.FolderOverride = null;
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }

        static DMRunLine Line(float time, DMRunEvent what, string monster = "") => new DMRunLine { Time = time, Event = what, Monster = monster };

        [Test]
        public void NumbersComeFromTheMoments()
        {
            var lines = new List<DMRunLine>
            {
                Line(0f, DMRunEvent.Start), Line(5f, DMRunEvent.Suspected, "A"),
                // Both after someone at once: counted once.
                Line(10f, DMRunEvent.Chase, "A"), Line(15f, DMRunEvent.Charge, "B"), Line(20f, DMRunEvent.GotNobody, "A"),
                Line(24f, DMRunEvent.Caught, "B"), Line(25f, DMRunEvent.GotSomeone, "B"),
                Line(90f, DMRunEvent.Chase, "A"), Line(100f, DMRunEvent.End)
            };
            DMRunNumbers n = DMRunNumbers.Of(lines);
            Assert.AreEqual((1, 2, 0, 1, 1, 1), (n.Suspected, n.Chases, n.ChaseCatches, n.Charges, n.ChargeCatches, n.Caught));
            Assert.AreEqual(25f, n.ChasedSeconds, 1e-3f, "10 to 25, and from 90 to the end");
            Assert.AreEqual(0.25f, n.ChasedPart, 1e-3f);
        }

        [Test]
        public void OldRunsAreClearedAway()
        {
            var lines = new List<DMRunLine> { Line(0f, DMRunEvent.Start), Line(1f, DMRunEvent.End) };
            for (int i = 0; i < 4; i++)
            {
                DMRunFile.Write(lines, new[] { "a, quest", "1", "", "", "1", "Success" }, 2);
                System.Threading.Thread.Sleep(5);
            }
            Assert.AreEqual(2, Directory.GetFiles(folder, "run_*.csv").Length, "the newest ones stay");
            string[] summary = File.ReadAllLines(DMRunFile.SummaryPath);
            Assert.AreEqual(5, summary.Length, "the short lines all stay, below their headings");
            Assert.IsTrue(summary.All(l => l.Split(',').Length == DMRunFile.Columns.Length), "a comma in a name moves nothing");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ADreamIsRecorded()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/ProcGen.unity", LoadSceneMode.Single);
            yield return null;
            Assert.IsTrue(NetworkManager.Singleton.StartHost(), "host started");
            yield return DMTestKit.Until(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.Local != null
                && DMMonster.All.Count > 1, 60f, "the dream starts");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            DMGameMode.Instance.SoloGetUp.Left = 0;
            DMDoll doll = DMDoll.Local;
            var recorder = DMGameState.Instance.GetComponent<DMRunRecorder>();
            DMGameState.Instance.AddBroken(120);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(recorder.Lines.Any(l => l.Event == DMRunEvent.Broke && l.Detail == "120"));

            DMMonster butler = DMMonster.All.OfType<DMButler>().First();
            doll.Down(new DMCaughtCause(butler, doll));
            yield return DMTestKit.Until(() => File.Exists(DMRunFile.SummaryPath), 10f, "the run is written down");
            DMRunLine caught = recorder.Lines.Single(l => l.Event == DMRunEvent.Caught);
            Assert.AreEqual((1, butler.DisplayName), (caught.Player, caught.Monster));
            string row = File.ReadAllLines(DMRunFile.SummaryPath)[1];
            StringAssert.Contains(",Failed,", row);
            StringAssert.DoesNotContain(DMGameState.Instance.Players[0].Name.ToString(), row + string.Concat(Directory.GetFiles(folder).Select(File.ReadAllText)), "no names");
            yield return DMTestKit.LeaveRoom();
        }
    }
}
#endif
