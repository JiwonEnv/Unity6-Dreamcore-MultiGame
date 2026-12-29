using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>The main menu with a made-up mouse: being on a line chooses it, a click presses it. Part of -dmuishot. UI Toolkit
    /// listens to a mouse only in the window in front, so with several running the others skip it.</summary>
    public class DMMouseCheck
    {
        public int Problems { get; private set; }

        public IEnumerator Run(DMOutGameUI ui)
        {
            if (!Application.isFocused)
            {
                Debug.Log("[DMMouse] skipped: not the window in front");
                yield break;
            }
            VisualElement root = ui.GetComponent<UIDocument>().rootVisualElement;
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            ui.Show(DMOutGameScreen.Title);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Click(mouse, new Vector2(Screen.width * 0.1f, Screen.height * 0.1f));
            Expect(ui.Current == DMOutGameScreen.Title, "a click beside the title's button does nothing");
            yield return Click(mouse, On(root.Q<Button>("start")));
            Expect(ui.Current == DMOutGameScreen.Menu, $"a click on it starts (now {ui.Current})");
            ui.Show(DMOutGameScreen.Menu);
            yield return new WaitForSecondsRealtime(0.6f);
            var line = root.Q<Button>("join-room");
            Vector2 place = On(line);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = place });
            yield return new WaitForSecondsRealtime(0.2f);
            Expect(ui.MenuLines.Chosen == line, $"the mouse on a line chooses it (now {ui.MenuLines.Chosen?.name})");
            Expect(ui.MenuLines.Pin.IsIn, "and the pin is stuck into it");
            yield return Click(mouse, place);
            Expect(ui.Current == DMOutGameScreen.JoinRoom, $"a click presses it (now {ui.Current})");
            InputSystem.RemoveDevice(mouse);
            ui.Show(DMOutGameScreen.Menu);
            Debug.Log($"[DMMouse] {(Problems == 0 ? "ALL FINE" : Problems + " PROBLEM(S)")}");
        }

        static Vector2 On(VisualElement line)
        {
            Rect all = line.panel.visualTree.worldBound;
            var at = new Vector2(line.worldBound.xMin + line.worldBound.height, line.worldBound.center.y);
            return new Vector2(at.x / all.width * Screen.width, (1f - at.y / all.height) * Screen.height);
        }

        static IEnumerator Click(Mouse mouse, Vector2 place)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = place }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
            yield return new WaitForSecondsRealtime(0.05f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = place });
            yield return new WaitForSecondsRealtime(0.05f);
        }

        void Expect(bool fine, string what)
        {
            if (!fine)
            {
                Problems++;
                Debug.LogWarning($"[DMMouse] PROBLEM {what}");
            }
        }
    }
}
