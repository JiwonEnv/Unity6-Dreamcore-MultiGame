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
    /// <summary>A repaired facility looks repaired: what stands in the workshop follows its level, once no screen covers it.</summary>
    public class DMRepairLookTests
    {
        string settingsPath;

        [SetUp]
        public void SetUp()
        {
            settingsPath = Path.Combine(Application.temporaryCachePath, $"dm_settings_repair_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return LeaveRoom();
            File.Delete(settingsPath);
            File.Delete(DMWorkshopSaveFile.FilePath);
            DMSettings.PathOverride = null;
            DMSettings.Reload();
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator FollowsTheLevel()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/Workshop.unity", LoadSceneMode.Single);
            yield return null;
            NetworkManager.Singleton.StartHost();
            yield return Until(() => DMWorkshop.Instance != null && DMWorkshop.Instance.IsOpen && DMDoll.Local != null, 40f, "the workshop");
            DMWorkshop workshop = DMWorkshop.Instance;
            DMShowWithLevel[] steps = Object.FindObjectsByType<DMShowWithLevel>(FindObjectsSortMode.None);
            foreach (DMFacilityData facility in workshop.Rules.facilities)
            {
                DMShowWithLevel[] own = steps.Where(s => s.Facility == facility).ToArray();
                Assert.IsNotEmpty(own, facility.name);
                yield return null;
                AssertShown(own, 0);
                for (int level = 1; level <= facility.levels.Count; level++)
                {
                    workshop.DebugBook.Save.money = 100000;
                    DMStationScreens.Instance.Panel.Open(new DMFacilityPage(workshop, facility));
                    Assert.IsTrue(workshop.DebugBook.Repair(facility));
                    workshop.DebugCommit();
                    yield return null;
                    yield return null;
                    AssertShown(own, level - 1);
                    DMStationScreens.Instance.Panel.Close();
                    yield return new WaitForSeconds(0.8f);
                    AssertShown(own, level);
                    Assert.IsTrue(own.All(s => s.transform.localScale == Vector3.one), "grown up");
                    Assert.IsTrue(own.Any(s => s.IsShown && !s.Fits(level - 1)), $"{facility.name}: level {level} shows something new");
                }
            }
        }

        static void AssertShown(DMShowWithLevel[] steps, int level)
        {
            foreach (DMShowWithLevel step in steps)
            {
                Assert.AreEqual(step.Fits(level), step.IsShown, $"{step.name} at level {level}");
                Assert.IsTrue(step.transform.Cast<Transform>().All(part => part.gameObject.activeSelf == step.IsShown), step.name);
            }
        }
    }
}
#endif
