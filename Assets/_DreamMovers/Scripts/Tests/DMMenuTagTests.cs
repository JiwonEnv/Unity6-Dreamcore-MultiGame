using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace DreamMovers.Tests
{
    /// <summary>The cloth label on the main menu (<see cref="DMMenuTag"/>): it is where the chosen line is and tells about it. Settings go to a temporary file.</summary>
    public class DMMenuTagTests
    {
        const string MenuScenePath = "Assets/_DreamMovers/Scenes/MainMenu.unity";

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true;
            DMSettings.PathOverride = Path.Combine(Application.temporaryCachePath, $"dm_tag_test_{System.Guid.NewGuid():N}.json");
            DMSettings.Reload();
        }

        [TearDown]
        public void TearDown()
        {
            File.Delete(DMSettings.PathOverride);
            DMSettings.PathOverride = null;
            DMSettings.Reload();
        }

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator ItGoesToTheChosenLine()
        {
            yield return SceneManager.LoadSceneAsync(MenuScenePath, LoadSceneMode.Single);
            yield return null;
            DMOutGameUI ui = DMOutGameUI.Instance;
            ui.Show(DMOutGameScreen.Menu);
            yield return new WaitForSecondsRealtime(1f);
            DMMenuTag tag = ui.MenuTag;
            VisualElement root = ui.GetComponent<UIDocument>().rootVisualElement;
            Assert.IsNotNull(tag);
            foreach (string name in new[] { "solo", "join-room", "quit" })
            {
                var line = root.Q<Button>(name);
                line.Focus();
                yield return new WaitForSecondsRealtime(0.8f);
                Assert.AreEqual(line, tag.Chosen, name);
                Assert.AreEqual(line.worldBound.center.y, tag.worldBound.center.y, 1.5f, $"{name}: beside its line");
                Assert.Greater(tag.worldBound.xMax, line.worldBound.xMin + line.resolvedStyle.paddingLeft, $"{name}: around its words");
                Assert.AreEqual(line.tooltip, root.Q<Label>("menu-about").text, name);
                Assert.IsNotEmpty(line.tooltip, $"{name}: something to say about it");
            }
        }
    }
}
