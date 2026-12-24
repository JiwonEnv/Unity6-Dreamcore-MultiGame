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
            Expect(first is Button, "the first press chooses a button");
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
            InputSystem.RemoveDevice(pad);
            InputSystem.settings.backgroundBehavior = background;
            Debug.Log($"[DMPad] {(Problems == 0 ? "ALL FINE" : Problems + " PROBLEM(S)")}");
        }

        IEnumerator Press(GamepadButton button)
        {
            const float held = 0.1f;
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
