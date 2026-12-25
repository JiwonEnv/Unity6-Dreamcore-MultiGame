using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace DreamMovers.Tests
{
    /// <summary>What comes and goes on the screens (<see cref="DMMotion"/>), and that it can be turned off. Settings go to a temporary file.</summary>
    public class DMMotionTests
    {
        const string MenuScenePath = "Assets/_DreamMovers/Scenes/MainMenu.unity";

        string settingsPath;
        VisualElement root;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            LogAssert.ignoreFailingMessages = true;
            settingsPath = Path.Combine(Application.temporaryCachePath, $"dm_motion_test_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
            yield return SceneManager.LoadSceneAsync(MenuScenePath, LoadSceneMode.Single);
            yield return null;
            root = DMOutGameUI.Instance.GetComponent<UIDocument>().rootVisualElement;
        }

        [TearDown]
        public void TearDown()
        {
            DMSettings.Current.ResetOptions();
            DMSettings.Current.Apply();
            File.Delete(settingsPath);
            DMSettings.PathOverride = null;
            DMSettings.Reload();
        }

        VisualElement Box()
        {
            var box = new VisualElement();
            box.style.width = 100f;
            box.style.height = 100f;
            box.style.display = DisplayStyle.None;
            root.Add(box);
            return box;
        }

        static IEnumerator Until(System.Func<bool> condition, string what)
        {
            float until = Time.realtimeSinceStartup + 3f;
            while (!condition() && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }
            Assert.IsTrue(condition(), what);
        }

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator ComesInAndGoesAway()
        {
            VisualElement box = Box();
            Assert.IsFalse(DMMotion.IsShown(box));
            DMMotion.Show(box, true);
            Assert.IsTrue(DMMotion.IsShown(box));
            yield return Until(() => box.resolvedStyle.opacity > 0.99f && box.resolvedStyle.transitionDuration.Max(t => t.value) > 0.05f, "there, and the time comes from the style");

            DMMotion.Show(box, false);
            Assert.IsFalse(DMMotion.IsShown(box), "gone as far as the game is concerned");
            Assert.AreEqual(DisplayStyle.Flex, box.style.display.value, "still seen on its way out");
            yield return Until(() => box.style.display.value == DisplayStyle.None, "then really gone");

            // Called back while leaving.
            DMMotion.Show(box, true);
            yield return null;
            DMMotion.Show(box, false);
            yield return null;
            DMMotion.Show(box, true);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(DMMotion.IsShown(box), "the old way out does not take it away");
            Assert.Greater(box.resolvedStyle.opacity, 0.99f);
        }

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator OnTheWayOutNothingCanBePressed()
        {
            int pressed = 0;
            VisualElement box = Box();
            var button = new Button(() => pressed++) { text = "확인" };
            box.Add(button);
            DMMotion.Show(box, true);
            yield return null;
            yield return null;
            Press(button);
            Assert.AreEqual(1, pressed);
            DMMotion.Show(box, false);
            Press(button);
            Assert.AreEqual(1, pressed, "a second press on a closing window");
        }

        static void Press(Button button)
        {
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
        }

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator NumbersRunToTheirNewValue()
        {
            var label = new Label();
            root.Add(label);
            var money = new DMCountUp(label, amount => $"{amount}원");
            money.Set(100);
            Assert.AreEqual("100원", label.text, "the first one is just there");
            money.Set(900);
            yield return Until(() => label.text != "100원", "it runs");
            Assert.AreNotEqual("900원", label.text);
            money.Set(500);
            yield return Until(() => label.text == "500원", "to the newest one");
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual("500원", label.text, "and stays");

            DMSettings.Current.reduceMotion = true;
            DMSettings.Current.Apply();
            yield return null;
            money.Set(7);
            Assert.AreEqual("7원", label.text, "nothing moves: at once");
            VisualElement box = Box();
            DMMotion.Show(box, true);
            yield return null;
            yield return null;
            Assert.AreEqual(0f, box.resolvedStyle.transitionDuration.Max(t => t.value));
        }
    }
}
