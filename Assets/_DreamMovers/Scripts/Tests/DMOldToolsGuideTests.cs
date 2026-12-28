#if UNITY_EDITOR
using System.Collections;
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
    /// <summary>The shelf with the old tools has its mark until something is taken along, and only before the first dream.</summary>
    public class DMOldToolsGuideTests
    {
        string folder;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Application.temporaryCachePath, $"dm_oldtools_{System.Guid.NewGuid():N}");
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

        [UnityTest, Timeout(120000)]
        public IEnumerator TheShelfIsPointedOutUntilSomethingIsTaken()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/Workshop.unity", LoadSceneMode.Single);
            yield return null;
            NetworkManager.Singleton.StartHost();
            yield return Until(() => DMRoomFlow.InWorkshop && DMWorkshop.Instance != null && DMWorkshop.Instance.IsOpen && DMDoll.Local != null && DMOldToolsGuide.Instance != null, 40f, "the workshop");
            yield return Until(() => DMOldToolsGuide.Instance.IsShown, 20f, "the mark, once the message is gone");

            DMWorkshop workshop = DMWorkshop.Instance;
            int tool = Enumerable.Range(0, workshop.Rules.equipment.items.Count).First(i => DMLoadouts.Instance.CanTake(0, i));
            DMLoadouts.Instance.ServerToggle(0, tool);
            yield return null;
            yield return null;
            Assert.IsFalse(DMOldToolsGuide.Instance.IsShown, "took something");
            DMLoadouts.Instance.ServerToggle(0, tool);
            yield return Until(() => DMOldToolsGuide.Instance.IsShown, 5f, "put back");

            workshop.DebugBook.Save.roundsPlayed = 1;
            workshop.DebugCommit();
            yield return Until(() => !DMOldToolsGuide.Instance.IsShown, 5f, "knows the way after the first dream");
        }
    }
}
#endif
