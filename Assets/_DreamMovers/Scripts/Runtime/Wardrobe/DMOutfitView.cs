using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The wardrobe screen (UI_Outfit.uxml): animal clothes, color and hat, each on a row of its own, and the name over the
    /// doll's head. Tried on in the dressing room (<see cref="DMDressingRoom"/>), which it fades in to.
    /// </summary>
    public class DMOutfitView
    {
        /// <summary>Seconds of the fade from black when the screen opens.</summary>
        const float FadeSeconds = 0.35f;

        class Row
        {
            public VisualElement Root;
            public Label Value;
            public Action<int> Step;
            public Func<DMLook, string> Text;
        }

        readonly Row[] rows;
        readonly TextField nameField;
        readonly VisualElement fade;
        float fadeLeft;
        int picked;
        DMLook? shown;
        bool typing;

        public DMOutfitView(VisualElement screen, Action close)
        {
            DMWardrobeData all = DMWardrobeData.Current;
            rows = new[]
            {
                Hook(screen, "costume", step => DMMyLook.Step(step, 0, 0), look => all.costumes[look.costume].displayName),
                Hook(screen, "color", step => DMMyLook.Step(0, step, 0), look => all.colors[look.color].displayName),
                Hook(screen, "hat", step => DMMyLook.Step(0, 0, step), look => all.hats[look.hat].displayName)
            };
            nameField = screen.Q<TextField>("doll-name");
            if (nameField != null)
            {
                nameField.maxLength = DMSettings.MaxNicknameLength;
                nameField.RegisterCallback<FocusInEvent>(_ => typing = true);
                nameField.RegisterCallback<FocusOutEvent>(_ => TakeName());
            }
            fade = screen.Q("outfit-fade");
            HookButton(screen, "outfit-done", close);
        }

        Row Hook(VisualElement screen, string name, Action<int> step, Func<DMLook, string> text)
        {
            var row = new Row { Root = screen.Q(name + "-row"), Value = screen.Q<Label>(name + "-name"), Step = step, Text = text };
            HookButton(screen, name + "-prev", () => Turn(row, -1));
            HookButton(screen, name + "-next", () => Turn(row, 1));
            return row;
        }

        static void HookButton(VisualElement screen, string name, Action action)
        {
            Button button = screen.Q<Button>(name);
            if (button == null)
            {
                Debug.LogWarning($"[DreamMovers] outfit screen: button '{name}' is missing");
                return;
            }
            // No focus, so Enter and the keys below always mean the same thing.
            button.focusable = false;
            button.clicked += action;
        }

        void Turn(Row row, int step)
        {
            picked = Array.IndexOf(rows, row);
            row.Step(step);
        }

        /// <summary>The name field has the keyboard.</summary>
        public bool IsTyping => typing;

        /// <summary>The screen just opened: start from black, as stepping into the dressing room.</summary>
        public void Open()
        {
            typing = false;
            shown = null;
            nameField?.SetValueWithoutNotify(DMSettings.Current.EnsureNickname());
            fadeLeft = FadeSeconds;
            if (fade != null)
            {
                fade.style.opacity = 1f;
            }
        }

        /// <summary>The screen closes: a name still being typed counts.</summary>
        public void Close() => TakeName();

        void TakeName()
        {
            if (!typing)
            {
                return;
            }
            typing = false;
            DMMyLook.Rename(nameField.value);
            // As it was taken: trimmed, or the old one when it was left empty.
            nameField.SetValueWithoutNotify(DMSettings.Current.EnsureNickname());
        }

        /// <summary>Every frame while open. Returns true when the player asked to close (Enter).</summary>
        public bool Tick(bool acceptKeys)
        {
            if (fade != null && fadeLeft > 0f)
            {
                fadeLeft = Mathf.Max(0f, fadeLeft - Time.unscaledDeltaTime);
                fade.style.opacity = fadeLeft / FadeSeconds;
            }
            bool close = acceptKeys && Keyboard.current != null && ReadKeys(Keyboard.current);
            DMLook look = DMMyLook.Worn;
            if (!shown.HasValue || !shown.Value.Equals(look))
            {
                shown = look;
                foreach (Row row in rows)
                {
                    if (row.Value != null)
                    {
                        row.Value.text = row.Text(look);
                    }
                }
            }
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].Root?.EnableInClassList("outfit-row--picked", i == picked);
            }
            return close;
        }

        bool ReadKeys(Keyboard keyboard)
        {
            bool enter = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
            if (typing)
            {
                // The letters belong to the name; Enter only finishes it.
                if (enter)
                {
                    nameField.Blur();
                    TakeName();
                }
                return false;
            }
            if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
            {
                rows[picked].Step(-1);
            }
            else if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
            {
                rows[picked].Step(1);
            }
            else if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
            {
                picked = DMMyLook.Wrap(picked - 1, rows.Length);
            }
            else if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
            {
                picked = DMMyLook.Wrap(picked + 1, rows.Length);
            }
            return enter;
        }
    }
}
