using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace DreamMovers.Tests
{
    /// <summary>The size options: what can be picked, and that a screen follows them at once. Settings go to a temporary file.</summary>
    public class DMScreenScaleTests
    {
        const string MenuScenePath = "Assets/_DreamMovers/Scenes/MainMenu.unity";

        string settingsPath;

        [SetUp]
        public void SetUp()
        {
            settingsPath = Path.Combine(Application.temporaryCachePath, $"dm_scale_test_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
        }

        [TearDown]
        public void TearDown()
        {
            // The panel is an asset: back to 100% before the player's own settings return.
            DMSettings.Current.ResetOptions();
            DMSettings.Current.Apply();
            File.Delete(settingsPath);
            DMSettings.PathOverride = null;
            DMSettings.Reload();
        }

        [Test]
        public void SizesStayInsideTheirLimits()
        {
            DMSettings settings = DMSettings.Current;
            Assert.AreEqual(1f, settings.uiSize);
            Assert.AreEqual(1f, settings.textSize);
            Assert.IsTrue(settings.showKeyHints);
            settings.uiSize = 5f;
            settings.textSize = 1.52f;
            settings.screenMargin = 0.5f;
            Assert.AreEqual(90f, settings.fieldOfView);
            settings.fieldOfView = 170f;
            settings.Save();
            DMSettings.Reload();
            Assert.AreEqual(DMScreenSettings.Current.widestView, DMSettings.Current.fieldOfView, 1e-4f);
            Assert.AreEqual(DMScreenSettings.Current.largest, DMSettings.Current.uiSize, 1e-4f);
            Assert.AreEqual(1.5f, DMSettings.Current.textSize, 1e-4f, "on a 10% step");
            Assert.AreEqual(DMScreenSettings.Current.largestMargin, DMSettings.Current.screenMargin, 1e-4f);

            float most = DMScreenSettings.Current.largestTogether;
            Assert.AreEqual(most, DMScreenScale.TextBeside(1f, 2f), 1e-4f);
            Assert.LessOrEqual(1.3f * DMScreenScale.TextBeside(1.3f, 2f), most + 1e-4f, "both together stop there");
            Assert.AreEqual(1f, DMScreenScale.TextBeside(most, 2f), 1e-4f);
        }

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator AScreenFollowsTheSizes()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync(MenuScenePath, LoadSceneMode.Single);
            yield return null;
            DMOutGameUI ui = DMOutGameUI.Instance;
            ui.Show(DMOutGameScreen.Menu);
            yield return null;
            yield return null;
            var document = ui.GetComponent<UIDocument>();
            VisualElement top = document.rootVisualElement.panel.visualTree;
            var button = document.rootVisualElement.Q<Button>("solo");
            float text = button.resolvedStyle.fontSize;
            float width = top.layout.width;
            Assert.GreaterOrEqual(top.layout.width, 1919f, "never less room than the design, on any screen shape");
            Assert.GreaterOrEqual(top.layout.height, 1079f);
            Assert.IsFalse(top.ClassListContains("dm-compact"));

            DMSettings.Current.uiSize = DMScreenSettings.Current.largest;
            DMSettings.Current.Apply();
            yield return null;
            yield return null;
            Assert.AreEqual(width / DMScreenSettings.Current.largest, top.layout.width, 2f, "larger, less room");
            Assert.IsTrue(top.ClassListContains("dm-compact"));

            DMSettings.Current.uiSize = 1f;
            DMSettings.Current.textSize = 1.1f;
            DMSettings.Current.highContrast = true;
            DMSettings.Current.screenMargin = 0.05f;
            DMSettings.Current.Apply();
            yield return null;
            yield return null;
            Assert.AreEqual(width, top.layout.width, 2f);
            Assert.AreEqual(text * 1.1f, button.resolvedStyle.fontSize, 1f, "only the texts grow");
            Assert.IsTrue(top.ClassListContains("dm-contrast"));
            VisualElement edge = document.rootVisualElement.Q(className: "dm-safe");
            Assert.AreEqual(5f, edge.style.left.value.value, 1e-3f);

            // Every option has its field, and picking one works at once.
            ui.SettingsView.Open();
            ui.Show(DMOutGameScreen.Settings);
            ui.SettingsView.ShowTab("accessibility");
            yield return null;
            var size = document.rootVisualElement.Q<DropdownField>("ui-size");
            Assert.AreEqual(1 + Mathf.RoundToInt((DMScreenSettings.Current.largest - 1f) / DMScreenSettings.Current.step), size.choices.Count, "every step up to the largest");
            size.value = "150%";
            yield return null;
            Assert.AreEqual(1.5f, DMSettings.Current.uiSize, 1e-4f);
            Assert.AreEqual(1.5f, document.panelSettings.scale, 1e-4f);
        }
    }
}
