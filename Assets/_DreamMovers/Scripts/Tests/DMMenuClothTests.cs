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
    /// <summary>The main menu's cloth: which button is lit and pinned (<see cref="DMMenuLines"/>), how it is pressed, and how the cloth unrolls (<see cref="DMMenuBanner"/>). Settings go to a temporary file.</summary>
    public class DMMenuClothTests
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
        public IEnumerator TheChosenLineIsLitAndPinned()
        {
            yield return SceneManager.LoadSceneAsync(MenuScenePath, LoadSceneMode.Single);
            yield return null;
            DMOutGameUI ui = DMOutGameUI.Instance;
            ui.Show(DMOutGameScreen.Menu);
            yield return new WaitForSecondsRealtime(1f);
            DMMenuLines lines = ui.MenuLines;
            VisualElement root = ui.GetComponent<UIDocument>().rootVisualElement;
            Assert.IsNotNull(lines);
            Assert.AreEqual("solo", lines.Chosen?.name, "one is lit from the start");
            Assert.IsFalse(lines.Pin.IsIn, "but nobody has chosen yet");
            foreach (string name in new[] { "solo", "join-room", "quit" })
            {
                var button = root.Q<Button>(name);
                button.Focus();
                for (float until = Time.realtimeSinceStartup + 0.6f; Time.realtimeSinceStartup < until;)
                {
                    yield return null;
                    Rect pin = lines.Pin.worldBound, room = lines.worldBound;
                    Assert.IsTrue(pin.yMin >= room.yMin && pin.xMax <= room.xMax, $"{name}: the pin {pin} would be cut off by {room}");
                }
                yield return new WaitForSecondsRealtime(0.8f);
                Assert.AreEqual(button, lines.Chosen, name);
                Assert.AreEqual(name, OnlyOneLit(lines), "only that one is lit");
                Assert.IsTrue(lines.Pin.IsIn, $"{name}: the pin is in");
                Vector2 point = lines.Pin.LocalToWorld(new Vector2(0f, lines.Pin.layout.height));
                Rect sewn = button.parent.Q(className: "menu-line-sewn--right").worldBound;
                Assert.Less(Vector2.Distance(point, sewn.center), 3f, $"{name}: its point is in the sewn-on button");
                Assert.LessOrEqual(button.resolvedStyle.paddingLeft + button.MeasureTextSize(button.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x,
                    button.layout.width - button.resolvedStyle.paddingRight + 1f, $"{name}: its words fit between the sewn-on buttons");
            }
        }

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator EveryLineIsAsLargeAndTheDollStandsOverItsName()
        {
            yield return SceneManager.LoadSceneAsync(MenuScenePath, LoadSceneMode.Single);
            yield return null;
            DMOutGameUI ui = DMOutGameUI.Instance;
            VisualElement root = ui.GetComponent<UIDocument>().rootVisualElement;
            Transform doll = GameObject.Find("Spot").transform;
            foreach (DMOutGameScreen screen in new[] { DMOutGameScreen.Title, DMOutGameScreen.Menu, DMOutGameScreen.JoinRoom, DMOutGameScreen.Menu })
            {
                ui.Show(screen);
                yield return new WaitForSecondsRealtime(2.5f);
                Rect all = root.panel.visualTree.worldBound, room = ui.DollRoom.worldBound;
                Vector3 feet = Camera.main.WorldToViewportPoint(doll.position);
                Assert.AreEqual(room.center.x / all.width, feet.x, 0.01f, $"{screen}: in the middle of its room");
                Assert.AreEqual(1f - room.yMax / all.height, feet.y, 0.01f, $"{screen}: on its lower edge");
            }
            Rect tag = root.Q("main-menu").Q(className: "name-tag").worldBound, place = ui.DollRoom.worldBound;
            Assert.AreEqual(place.center.x, tag.center.x, 2f, "its name is right below");
            Assert.Greater(tag.yMin, place.yMax);
            Assert.AreEqual(ui.Banner.worldBound.xMax, place.xMin, 2f, "all that the cloth leaves free");
            Vector2 size = ui.MenuLines.Q<DMMenuLine>().layout.size;
            float letters = ui.MenuLines.Q<Button>().resolvedStyle.fontSize;
            ui.MenuLines.Query<DMMenuLine>().ForEach(line =>
            {
                Assert.AreEqual(size, line.layout.size, line.Button.name);
                Assert.AreEqual(letters, line.Button.resolvedStyle.fontSize, line.Button.name);
            });
        }

        static string OnlyOneLit(DMMenuLines lines)
        {
            var lit = lines.Query(className: "menu-line--on").ToList();
            Assert.AreEqual(1, lit.Count);
            return lit[0].Q<Button>().name;
        }

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator ThePinOnlyGoesIntoTheLastOfManyLines()
        {
            yield return SceneManager.LoadSceneAsync(MenuScenePath, LoadSceneMode.Single);
            yield return null;
            DMOutGameUI ui = DMOutGameUI.Instance;
            ui.Show(DMOutGameScreen.Menu);
            yield return new WaitForSecondsRealtime(0.5f);
            VisualElement root = ui.GetComponent<UIDocument>().rootVisualElement;
            foreach (string name in new[] { "solo", "create-room", "join-room", "settings", "quit" })
            {
                root.Q<Button>(name).Focus();
                Assert.IsFalse(ui.MenuLines.Pin.IsIn, $"{name}: out at once");
            }
            Assert.AreEqual(1, root.Q("main-menu").Query<DMMenuPin>().ToList().Count);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(ui.MenuLines.Pin.IsIn);
            Assert.AreEqual(root.Q<Button>("quit").worldBound.center.y, ui.MenuLines.Pin.LocalToWorld(new Vector2(0f, ui.MenuLines.Pin.layout.height)).y, 3f);
        }

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator TheClothUnrollsOnlyFromTheTitle()
        {
            yield return SceneManager.LoadSceneAsync(MenuScenePath, LoadSceneMode.Single);
            yield return null;
            DMOutGameUI ui = DMOutGameUI.Instance;
            ui.Show(DMOutGameScreen.Title);
            yield return null;
            ui.Show(DMOutGameScreen.Menu);
            Assert.IsTrue(ui.Banner.IsUnrolling);
            var quit = ui.GetComponent<UIDocument>().rootVisualElement.Q<Button>("quit");
            var scroll = ui.Banner.Q<ScrollView>();
            yield return new WaitForSecondsRealtime(0.05f);
            DisplayStyle scroller = scroll.verticalScroller.resolvedStyle.display;
            float farthest = 0f;
            Vector2 place = quit.parent.LocalToWorld(quit.layout.center);
            for (float until = Time.realtimeSinceStartup + 0.3f; Time.realtimeSinceStartup < until;)
            {
                yield return null;
                Assert.Less(Vector2.Distance(place, quit.worldBound.center), 1f, "in the roll it already is where it will come out");
            }
            for (float until = Time.realtimeSinceStartup + 1.1f; Time.realtimeSinceStartup < until;)
            {
                yield return null;
                farthest = Mathf.Max(farthest, Vector2.Distance(place, quit.worldBound.center));
                Assert.AreEqual(scroller, scroll.verticalScroller.resolvedStyle.display, "the swinging does not bring up a scroll bar");
            }
            Assert.IsFalse(ui.Banner.IsUnrolling, "it is out within that time");
            Assert.Greater(farthest, 1f, "the buttons go with the cloth");
            yield return new WaitForSecondsRealtime(1.6f);
            Assert.IsNull(quit.parent.style.translate.keyword == StyleKeyword.Null ? null : "moved", "and are let go when it is still");

            ui.Show(DMOutGameScreen.JoinRoom);
            yield return null;
            ui.Show(DMOutGameScreen.Menu);
            Assert.IsFalse(ui.Banner.IsUnrolling, "back from another screen it just hangs there");

            // An arrow key does not wait for it.
            ui.Show(DMOutGameScreen.Title);
            yield return null;
            ui.Show(DMOutGameScreen.Menu);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.IsTrue(ui.Banner.IsUnrolling);
            VisualElement top = quit.panel.visualTree;
            using (NavigationMoveEvent move = NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Down))
            {
                move.target = top;
                top.SendEvent(move);
            }
            Assert.IsFalse(ui.Banner.IsUnrolling);

            DMSettings.Current.reduceMotion = true;
            DMSettings.Current.Apply();
            ui.Show(DMOutGameScreen.Title);
            yield return null;
            ui.Show(DMOutGameScreen.Menu);
            Assert.IsFalse(ui.Banner.IsUnrolling, "nor does it move for who has turned that off");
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
            Assert.AreEqual(join, ui.MenuLines.Chosen);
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
            // The panel outlives the scene and would remember the pointer there.
            using (PointerMoveEvent away = PointerMoveEvent.GetPooled(new Event { type = EventType.MouseMove, mousePosition = Vector2.one }))
            {
                join.panel.visualTree.SendEvent(away);
            }
            yield return null;
            Assert.AreEqual(join, ui.MenuLines.Chosen);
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
