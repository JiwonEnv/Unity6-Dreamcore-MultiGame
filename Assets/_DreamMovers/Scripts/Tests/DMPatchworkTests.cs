#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>The quilt in the workshop: a patch for every dream that went well, kept in the save and shown to everyone.</summary>
    public class DMPatchworkTests
    {
        readonly List<Object> made = new List<Object>();
        string settingsPath;

        [SetUp]
        public void SetUp()
        {
            settingsPath = Path.Combine(Application.temporaryCachePath, $"dm_settings_patches_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return LeaveRoom();
            made.ForEach(Object.Destroy);
            made.Clear();
            foreach (string file in new[] { settingsPath, DMCollection.FilePath, DMWorkshopSaveFile.FilePath, DMSafeFile.PreviousOf(DMWorkshopSaveFile.FilePath) })
            {
                File.Delete(file);
            }
            DMSettings.PathOverride = null;
            DMSettings.Reload();
        }

        T New<T>(string name) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            asset.name = name;
            made.Add(asset);
            return asset;
        }

        static readonly List<DMStoredItem> NoLoot = new List<DMStoredItem>();

        [Test]
        public void OnlyDreamsThatWentWellLeaveAPatchAndTheOldestMakesRoom()
        {
            var rules = New<DMWorkshopRules>("Rules");
            rules.patchwork = New<DMPatchworkSettings>("Patchwork");
            rules.patchwork.columns = 3;
            rules.patchwork.rows = 1;
            var book = new DMWorkshopBook(rules, new DMWorkshopSave());
            book.StartOver();
            book.Save.money = 100000;
            book.FinishRound(false, NoLoot, New<DMQuestData>("Lost"));
            Assert.IsEmpty(book.Save.patches, "a lost dream leaves nothing");
            foreach (string name in new[] { "A", "B", "C", "D" })
            {
                book.FinishRound(true, NoLoot, New<DMQuestData>(name));
            }
            CollectionAssert.AreEqual(new[] { "B", "C", "D" }, book.Save.patches.Select(p => p.quest));

            rules.patchwork.on = false;
            book.FinishRound(true, NoLoot, New<DMQuestData>("E"));
            Assert.AreEqual(3, book.Save.patches.Count, "switched off: none is added and none is lost");
        }

        [Test]
        public void PatchesAreSewnStitchByStitchInTheirOwnPlace()
        {
            var motif = New<DMPatchMotif>("Motif");
            string empty = new string(DMPatchMotif.Empty, DMPatchMotif.Size);
            motif.picture = string.Join("\n", Enumerable.Repeat(empty, DMPatchMotif.Size - 1).Prepend("##" + empty.Substring(2)));
            Assert.IsTrue(motif.IsWellDrawn);
            Assert.AreEqual(2, motif.Stitches().Count);

            var painter = new DMPatchPainter(2, 2);
            Color32[] Painted(int place, int stitches)
            {
                System.Array.Clear(painter.Pixels, 0, painter.Pixels.Length);
                painter.Patch(place, motif, Color.white, stitches);
                return painter.Pixels.ToArray();
            }
            Color32[] bare = Painted(3, 0), half = Painted(3, 1), whole = Painted(3, int.MaxValue);
            int Differs(Color32[] a, Color32[] b) => a.Zip(b, (x, y) => x.Equals(y) ? 0 : 1).Sum();
            Assert.AreEqual(16, Differs(bare, half), "one stitch");
            Assert.AreEqual(32, Differs(bare, whole), "both of them");
            // The last place is at the bottom right, and nothing is painted outside it.
            for (int i = 0; i < whole.Length; i++)
            {
                bool inside = i % painter.Width >= DMPatchPainter.Cell && i / painter.Width < DMPatchPainter.Cell;
                Assert.AreEqual(inside, whole[i].a > 0, $"pixel {i}");
            }

            motif.picture = "#";
            Assert.IsFalse(motif.IsWellDrawn, "too small a picture is told by the project check");
            Assert.AreEqual(1, motif.Stitches().Count, "and does no harm in the game");
        }

        [UnityTest]
        public IEnumerator TheWallShowsWhatIsSavedAndSewsTheNewOne()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return OpenWorkshop();
            DMWorkshop workshop = DMWorkshop.Instance;
            var wall = Object.FindFirstObjectByType<DMPatchworkWall>();
            Assert.IsNotNull(wall, "the wall is in the scene");
            yield return Until(() => wall.Picture != null, 5f, "the quilt");
            Assert.AreEqual(0, wall.ShownCount);
            Assert.IsTrue(workshop.Rules.questBoard.Quests.All(q => q.patch != null), "every quest has a patch of its own");

            DMWorkshopBook book = workshop.DebugBook;
            Color32[] before = wall.Picture.GetPixels32();
            book.FinishRound(true, NoLoot, workshop.Rules.questBoard.Quests[0]);
            book.Save.patches.Add(new DMSavedPatch { quest = "a quest that is gone", strength = "" });
            workshop.DebugCommit();
            yield return Until(() => wall.ShownCount == 2, 5f, "both patches");
            Assert.IsNull(workshop.QuestOf(workshop.Patches[1]), "one from a quest no longer in the game gets the plain picture");
            Assert.AreNotEqual(before, wall.Picture.GetPixels32());
            Assert.AreEqual(2, DMWorkshopSaveFile.Load().patches.Count, "saved");

            // Home from a dream: the newest is not there at first, and then it is.
            workshop.DebugShow(new DMRoundSettlement { Round = 2, Success = true });
            // The way the room does it: its state stays.
            NetworkManager.Singleton.SceneManager.LoadScene("Workshop", LoadSceneMode.Single);
            yield return Until(() => wall == null && Object.FindFirstObjectByType<DMPatchworkWall>() is DMPatchworkWall next && next.Picture != null, 20f, "the quilt again");
            wall = Object.FindFirstObjectByType<DMPatchworkWall>();
            Assert.AreEqual(1, wall.ShownCount);
            yield return Until(() => wall.ShownCount == 2, workshop.Rules.Quilt.waitSeconds + workshop.Rules.Quilt.sewSeconds + 10f, "the new one is sewn");
        }

        static IEnumerator OpenWorkshop()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/Workshop.unity", LoadSceneMode.Single);
            yield return null;
            NetworkManager.Singleton.StartHost();
            yield return Until(() => DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.IsReady && DMDoll.Local != null && DMWorkshop.Instance.IsOpen, 40f, "the workshop");
        }
    }
}
#endif
