#if UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>Several workshops side by side: each in its own file, only looked at in the menu, emptied without losing the file.</summary>
    public class DMWorkshopSlotsTests
    {
        string folder;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Application.temporaryCachePath, $"dm_slots_{System.Guid.NewGuid():N}");
            Directory.CreateDirectory(folder);
            DMSettings.PathOverride = Path.Combine(folder, "settings.json");
            DMSettings.Reload();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return LeaveRoom();
            Directory.Delete(folder, true);
            DMSettings.PathOverride = null;
            DMSettings.Reload();
        }

        static DMWorkshopSave With(int money) => new DMWorkshopSave { started = true, money = money };

        [Test]
        public void EachWorkshopHasItsOwnFile()
        {
            Assert.AreEqual(0, DMWorkshopSlots.Current);
            StringAssert.EndsWith("settings_workshop.json", DMWorkshopSaveFile.FilePath, "the save from before there were several");
            Assert.IsFalse(DMWorkshopSlots.AnyStarted);
            DMWorkshopSaveFile.Write(With(100));
            DMWorkshopSlots.Choose(2);
            Assert.IsFalse(DMWorkshopSaveFile.Load().started, "the third is empty");
            DMWorkshopSaveFile.Write(With(300));
            DMSettings.Reload();
            Assert.AreEqual(2, DMWorkshopSlots.Current, "remembered");
            Assert.AreEqual(300, DMWorkshopSaveFile.Load().money);
            Assert.AreEqual(100, DMWorkshopSlots.Look(0).money);
            Assert.IsNull(DMWorkshopSlots.Look(1));
            DMSettings.Current.ResetOptions();
            Assert.AreEqual(2, DMWorkshopSlots.Current, "not an option to reset");
        }

        [Test]
        public void LookingChangesNothingAndEmptyingKeepsTheFile()
        {
            string path = DMWorkshopSlots.PathOf(0);
            DMWorkshopSaveFile.Write(With(100));
            DMWorkshopSaveFile.Write(With(200));
            File.WriteAllText(path, "{ broken");
            Assert.AreEqual(100, DMWorkshopSlots.Look(0).money, "the one before");
            Assert.AreEqual("{ broken", File.ReadAllText(path), "left as it is for the real loading");
            Assert.IsFalse(DMSafeFile.TakeNotice(out _));

            DMWorkshopSaveFile.Write(With(500));
            LogAssert.ignoreFailingMessages = true;
            DMWorkshopSlots.Clear(0);
            Assert.IsNull(DMWorkshopSlots.Look(0));
            Assert.IsFalse(DMWorkshopSaveFile.Load().started, "not even the one before comes back");
            Assert.AreEqual(1, Directory.GetFiles(folder, "*.bak").Length, "still on the disk");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheMenuAsksOnlyWhenThereIsSomethingToChoose()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync(DMSession.MenuScene, LoadSceneMode.Single);
            yield return null;
            DMOutGameUI ui = DMOutGameUI.Instance;
            ui.Show(DMOutGameScreen.Menu);
            int went = 0;
            ui.AskWorkshop(() => went++);
            Assert.AreEqual((1, DMOutGameScreen.Menu), (went, ui.Current), "a first player goes straight on");

            DMWorkshopSaveFile.Write(With(1234));
            ui.AskWorkshop(ui.PlaySolo);
            Assert.AreEqual(DMOutGameScreen.Workshops, ui.Current);
            VisualElement screen = ui.GetComponent<UIDocument>().rootVisualElement.Q("workshops-screen");
            var details = screen.Query<Label>(className: "workshop-detail").ToList();
            Assert.AreEqual(DMWorkshopSlots.Count, details.Count);
            StringAssert.Contains("1,234", details[0].text);
            StringAssert.Contains("비어 있음", details[1].text);
            ui.CloseWorkshops();
            Assert.AreEqual(DMOutGameScreen.Menu, ui.Current);

            ui.AskWorkshop(ui.PlaySolo);
            ui.Picker.Choose(1);
            yield return null;
            Assert.AreEqual(DMRoomFlowSettings.Current.soloSkipsWaitingRoom, DMSession.IsLoadingWorkshop);
            yield return Until(() => DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null, 40f, "a place to start in");
            Assert.AreEqual(1, DMWorkshopSlots.Current);
            if (!DMRoomFlowSettings.Current.soloSkipsWaitingRoom)
            {
                Assert.IsTrue(DMRoomFlow.EnterWorkshop());
            }
            yield return Until(() => DMRoomFlow.InWorkshop && DMWorkshopSlots.Look(1) != null, 40f, "begun in the second");
            Assert.AreEqual(1234, DMWorkshopSlots.Look(0).money, "the first is as it was");
        }
    }
}
#endif
