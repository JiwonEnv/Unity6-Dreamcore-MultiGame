using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace DreamMovers.Tests
{
    /// <summary>The cloth label on the main menu (<see cref="DMMenuTag"/>): it is where the chosen line is, and how that line is pressed. Settings go to a temporary file.</summary>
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
                Assert.AreEqual(0f, line.resolvedStyle.backgroundColor.a, 0.01f, $"{name}: the cloth is its background");
                Color words = line.resolvedStyle.color;
                Color cloth = tag.resolvedStyle.backgroundColor;
                Assert.Greater(Mathf.Abs(words.grayscale - cloth.grayscale), 0.5f, $"{name}: {words} can be read on {cloth}");
            }
        }

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator TheMarkIsStillThereAfterAnotherScreen([Values(false, true)] bool withPad)
        {
            yield return SceneManager.LoadSceneAsync(MenuScenePath, LoadSceneMode.Single);
            yield return null;
            DMOutGameUI ui = DMOutGameUI.Instance;
            VisualElement root = ui.GetComponent<UIDocument>().rootVisualElement;
            DMLastInput.Use(withPad);
            ui.Show(DMOutGameScreen.Menu);
            yield return new WaitForSecondsRealtime(0.5f);
            var join = root.Q<Button>("join-room");
            join.Focus();
            yield return null;
            ui.Show(DMOutGameScreen.JoinRoom);
            yield return new WaitForSecondsRealtime(0.5f);
            ui.Show(DMOutGameScreen.Menu);
            yield return new WaitForSecondsRealtime(0.5f);
            DMLastInput.Use(false);
            Assert.AreEqual(join, ui.MenuTag.Chosen);
        }

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator AClickPressesTheLine()
        {
            yield return SceneManager.LoadSceneAsync(MenuScenePath, LoadSceneMode.Single);
            yield return null;
            DMOutGameUI ui = DMOutGameUI.Instance;
            ui.Show(DMOutGameScreen.Menu);
            yield return new WaitForSecondsRealtime(0.5f);
            var join = ui.GetComponent<UIDocument>().rootVisualElement.Q<Button>("join-room");
            Click(join);
            yield return null;
            Assert.AreEqual(join, ui.MenuTag.Chosen);
            Assert.AreEqual(DMOutGameScreen.JoinRoom, ui.Current);
        }

        /// <summary>Without a window in front no real mouse gets here: that is DMMouseCheck.</summary>
        static void Click(VisualElement on)
        {
            foreach (EventType type in new[] { EventType.MouseDown, EventType.MouseUp })
            {
                var mouse = new Event { type = type, mousePosition = on.worldBound.center, button = 0, clickCount = 1 };
                using EventBase pointer = type == EventType.MouseDown ? PointerDownEvent.GetPooled(mouse) : PointerUpEvent.GetPooled(mouse);
                pointer.target = on;
                on.SendEvent(pointer);
            }
        }

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator EnterPressesTheMarkedLine()
        {
            InputSettings.BackgroundBehavior background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSettings.EditorInputBehaviorInPlayMode editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                yield return SceneManager.LoadSceneAsync(MenuScenePath, LoadSceneMode.Single);
                yield return null;
                DMOutGameUI ui = DMOutGameUI.Instance;
                VisualElement root = ui.GetComponent<UIDocument>().rootVisualElement;
                ui.Show(DMOutGameScreen.Title);
                yield return new WaitForSecondsRealtime(0.5f);
                foreach (Key key in new[] { Key.Space, Key.A, Key.Escape, Key.Enter })
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                    yield return new WaitForSecondsRealtime(0.2f);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    yield return new WaitForSecondsRealtime(0.2f);
                    Assert.AreEqual(key == Key.Enter ? DMOutGameScreen.Menu : DMOutGameScreen.Title, ui.Current, $"{key} on the title");
                }
                var join = root.Q<Button>("join-room");
                // Marked, as by the mouse, but without the focus.
                join.Focus();
                yield return null;
                join.Blur();
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
                yield return new WaitForSecondsRealtime(0.2f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitForSecondsRealtime(0.2f);
                Assert.AreEqual(DMOutGameScreen.JoinRoom, ui.Current);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = editor;
#endif
            }
        }
    }
}
