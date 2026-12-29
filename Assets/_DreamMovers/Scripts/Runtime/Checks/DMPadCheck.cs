using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>Walks through the menu, a screen of the workshop and a dream with a made-up gamepad and says so in the log when a button does nothing. Part of -dmuishot.
    /// UI Toolkit listens only in the window in front, so with several running the others leave out what it does itself.</summary>
    public class DMPadCheck
    {
        public int Problems { get; private set; }

        /// <summary>Taken while a row of the settings is chosen.</summary>
        public IEnumerator Picture { get; set; }

        Gamepad pad;

        public IEnumerator Run(DMOutGameUI ui)
        {
            InputSettings.BackgroundBehavior background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            bool wasPad = DMLastInput.IsPad;
            DMLastInput.Use(false);
            pad = InputSystem.AddDevice<Gamepad>();
            FocusController focus = ui.GetComponent<UIDocument>().rootVisualElement.focusController;
            ui.Show(DMOutGameScreen.Title);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Press(GamepadButton.West);
            Expect(ui.Current == DMOutGameScreen.Title, "X does nothing on the title");
            yield return Press(GamepadButton.South);
            Expect(ui.Current == DMOutGameScreen.Menu, $"A starts (now {ui.Current})", true);
            DMLastInput.Use(false);
            ui.Show(DMOutGameScreen.Menu);
            DMScreenKit.DropFocus(ui.GetComponent<UIDocument>().rootVisualElement);
            Button marked = ui.MenuLines.Chosen;
            yield return Press(GamepadButton.DpadDown);
            Focusable first = focus.focusedElement;
            Expect(first is Button && first != marked, $"the first press goes on from the marked line (now {(first as VisualElement)?.name})", true);
            yield return Press(GamepadButton.DpadDown);
            Expect(focus.focusedElement is Button && focus.focusedElement != first, "the next press moves on", true);
            yield return Press(GamepadButton.DpadUp);
            Expect(focus.focusedElement == first, "up goes back", true);
            // The menu's own order may change: straight to the one that opens another screen.
            ui.GetComponent<UIDocument>().rootVisualElement.Q<Button>("join-room")?.Focus();
            yield return Press(GamepadButton.South);
            Expect(ui.Current == DMOutGameScreen.JoinRoom, "A presses what is chosen", true);
            ui.Show(DMOutGameScreen.JoinRoom);
            yield return Press(GamepadButton.East);
            Expect(ui.Current == DMOutGameScreen.Menu, "B goes back");
            yield return new WaitForSecondsRealtime(0.4f);
            Expect(ui.MenuLines.Chosen?.name == "join-room", $"to the line it came from (now {ui.MenuLines.Chosen?.name})");
            yield return Settings(ui, focus);
            TakeAway();
            DMLastInput.Use(wasPad);
            InputSystem.settings.backgroundBehavior = background;
            Debug.Log($"[DMPad] {(Problems == 0 ? "ALL FINE" : Problems + " PROBLEM(S)")}");
        }

        /// <summary>From the tabs down to a row, which then shows that it is chosen, and its bar moved.</summary>
        IEnumerator Settings(DMOutGameUI ui, FocusController focus)
        {
            ui.SettingsView.Open();
            ui.SettingsView.ShowTab("audio");
            ui.Show(DMOutGameScreen.Settings);
            VisualElement screen = ui.GetComponent<UIDocument>().rootVisualElement.Q("settings-screen");
            yield return Press(GamepadButton.DpadDown);
            yield return Press(GamepadButton.DpadDown);
            var row = screen.Q(className: "field--chosen") as SliderInt;
            Expect(row != null, $"down from the tabs chooses a row (now {(focus.focusedElement as VisualElement)?.name})", true);
            if (row != null)
            {
                int before = row.value;
                yield return Press(GamepadButton.DpadLeft);
                Expect(row.value < before, "left turns it down", true);
                row.value = before;
            }
            // Straight down from the tabs to the button at the bottom, on every page.
            foreach (string page in DMSettingsScreen.Tabs)
            {
                ui.SettingsView.ShowTab(page);
                screen.Q<Button>("tab-graphics").Focus();
                const int most = 40;
                for (int i = 0; i < most && !AtTheBottom(focus); i++)
                {
                    yield return Press(GamepadButton.DpadDown, 0.06f);
                }
                Expect(AtTheBottom(focus), $"down reaches the bottom of '{page}' (now {(focus.focusedElement as VisualElement)?.name})", true);
            }
            ui.SettingsView.ShowTab("audio");
            screen.Q("music-volume").Focus();
            if (Picture != null)
            {
                yield return Picture;
            }
            ui.SettingsView.Close();
            ui.Show(DMOutGameScreen.Menu);
        }

        /// <summary>A station's screen, then a dream: walking, looking, the wheel of emotes, the menu and back. The doll ends where it began.</summary>
        public IEnumerator Play(DMOutGameUI ui)
        {
            InputSettings.BackgroundBehavior background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            bool wasPad = DMLastInput.IsPad;
            pad = InputSystem.AddDevice<Gamepad>();
            DMDoll doll = DMDoll.Local;
            Vector3 from = doll.transform.position;
            float facing = doll.transform.eulerAngles.y;
            yield return Hold(new GamepadState { leftStick = Vector2.down }, 0.6f);
            Expect(UnityEngine.Cursor.lockState == CursorLockMode.Locked, "touching the gamepad is enough to play", true);
            Expect(Vector3.Distance(from, doll.transform.position) > 0.3f, "the left stick walks", true);
            // Taking pictures the same sticks and buttons fly the camera, and the doll stays as it is.
            ui.Show(DMOutGameScreen.Photo);
            yield return new WaitForSecondsRealtime(0.3f);
            Vector3 stood = doll.transform.position;
            float looked = doll.transform.eulerAngles.y;
            yield return Hold(new GamepadState(GamepadButton.RightShoulder) { leftStick = Vector2.up, rightStick = Vector2.right }, 0.4f);
            yield return Press(GamepadButton.RightStick);
            yield return Press(GamepadButton.South);
            Expect(ui.Current == DMOutGameScreen.Photo && UnityEngine.Cursor.lockState == CursorLockMode.Locked, "the camera has the mouse", true);
            Expect(Vector3.Distance(stood, doll.transform.position) < 0.05f && Mathf.Abs(Mathf.DeltaAngle(looked, doll.transform.eulerAngles.y)) < 1f, "taking pictures does not move the doll");
            // On the keyboard the camera goes down with the key that crouches.
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftCtrl));
            yield return new WaitForSecondsRealtime(0.3f);
            Expect(!doll.IsCrouched, "nor crouch it");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSecondsRealtime(0.1f);
            InputSystem.RemoveDevice(keyboard);
            DMLastInput.Use(true);
            ui.Show(DMOutGameScreen.None);
            DMMenuCursor.GiveToPlay();
            yield return new WaitForSecondsRealtime(0.2f);
            yield return Hold(new GamepadState { rightStick = Vector2.right }, 0.4f);
            Expect(Mathf.Abs(Mathf.DeltaAngle(facing, doll.transform.eulerAngles.y)) > 15f, "the right stick turns", true);
            yield return Hold(new GamepadState(GamepadButton.DpadUp) { rightStick = Vector2.right }, 0.3f);
            Expect(doll.Emote.Current != null, "the cross up and the right stick choose an emote", true);
            doll.Emote.Stop();
            // All of it with the cross held.
            InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.DpadUp));
            yield return new WaitForSecondsRealtime(0.1f);
            InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.DpadUp, GamepadButton.RightShoulder));
            yield return new WaitForSecondsRealtime(0.1f);
            yield return Hold(new GamepadState(GamepadButton.DpadUp) { rightStick = Vector2.right }, 0.3f);
            Expect(doll.Emote.Current == null && DMQuickTalk.Instance.Said.Count == 1, "the shoulder button leads on to the things to say", true);
            yield return Press(GamepadButton.Start);
            Expect(ui.Current == DMOutGameScreen.Pause, "the menu button opens the menu");
            yield return Press(GamepadButton.East);
            Expect(ui.Current == DMOutGameScreen.None, "B closes it");
            yield return null;
            Expect(!doll.IsCrouched, "and does nothing else", true);
            TakeAway();
            DMLastInput.Use(wasPad);
            InputSystem.settings.backgroundBehavior = background;
            doll.OwnerTeleport(from, facing);
            Debug.Log($"[DMPad] playing: {(Problems == 0 ? "ALL FINE" : Problems + " PROBLEM(S)")}");
        }

        /// <summary>In a screen of the workshop that is open.</summary>
        public IEnumerator Station()
        {
            InputSettings.BackgroundBehavior background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            bool wasPad = DMLastInput.IsPad;
            pad = InputSystem.AddDevice<Gamepad>();
            VisualElement screen = DMStationScreens.TopRoot;
            yield return Press(GamepadButton.DpadDown);
            var chosen = screen.focusController.focusedElement as VisualElement;
            Expect(chosen != null && screen.Contains(chosen), "the first press chooses something on it", true);
            yield return Press(GamepadButton.East);
            Expect(!DMStationScreens.IsAnyOpen, "B closes it");
            TakeAway();
            DMLastInput.Use(wasPad);
            InputSystem.settings.backgroundBehavior = background;
        }

        /// <summary>Not as if it ran out of battery: that opens the menu.</summary>
        void TakeAway()
        {
            DMLastInput.Use(false);
            InputSystem.RemoveDevice(pad);
        }

        IEnumerator Hold(GamepadState state, float seconds)
        {
            InputSystem.QueueStateEvent(pad, state);
            yield return new WaitForSecondsRealtime(seconds);
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return new WaitForSecondsRealtime(0.1f);
        }

        static bool AtTheBottom(FocusController focus) => focus.focusedElement is Button { name: "close" or "defaults" };

        IEnumerator Press(GamepadButton button, float held = 0.1f)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState(button));
            yield return new WaitForSecondsRealtime(held);
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return new WaitForSecondsRealtime(held);
        }

        void Expect(bool met, string what, bool onlyInFront = false)
        {
            if (!met && onlyInFront && !Application.isFocused)
            {
                Debug.Log($"[DMPad] NOT LOOKED AT {what}: this window is not in front");
            }
            else if (!met)
            {
                Problems++;
                Debug.Log($"[DMPad] PROBLEM {what}: not so");
            }
        }
    }
}
