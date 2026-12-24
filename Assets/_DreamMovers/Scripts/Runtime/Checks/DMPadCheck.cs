using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>Walks through the menu with a made-up gamepad and says so in the log when a button does nothing. Part of -dmuishot.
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
            pad = InputSystem.AddDevice<Gamepad>();
            FocusController focus = ui.GetComponent<UIDocument>().rootVisualElement.focusController;
            ui.Show(DMOutGameScreen.Menu);
            yield return Press(GamepadButton.DpadDown);
            Focusable first = focus.focusedElement;
            Expect(first is Button { name: "solo" }, $"the first press chooses the first button (now {(first as VisualElement)?.name})", true);
            yield return Press(GamepadButton.DpadDown);
            Expect(focus.focusedElement is Button && focus.focusedElement != first, "the next press moves on", true);
            yield return Press(GamepadButton.DpadUp);
            Expect(focus.focusedElement == first, "up goes back", true);
            // The menu's own order may change: straight to the one that opens another screen.
            ui.GetComponent<UIDocument>().rootVisualElement.Q<Button>("credits")?.Focus();
            yield return Press(GamepadButton.South);
            Expect(ui.Current == DMOutGameScreen.Credits, "A presses what is chosen", true);
            ui.Show(DMOutGameScreen.Credits);
            yield return Press(GamepadButton.East);
            Expect(ui.Current == DMOutGameScreen.Menu, "B goes back");
            yield return Settings(ui, focus);
            InputSystem.RemoveDevice(pad);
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
            foreach (string page in new[] { "graphics", "audio", "voice", "accessibility", "language" })
            {
                ui.SettingsView.ShowTab(page);
                screen.Q<Button>("tab-graphics").Focus();
                const int most = 20;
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
