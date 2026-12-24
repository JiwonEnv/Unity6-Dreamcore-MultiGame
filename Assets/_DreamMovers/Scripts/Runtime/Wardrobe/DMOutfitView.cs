using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The wardrobe screen (UI_Outfit.uxml): animal clothes, color and hat, each on a row of its own, and the name over the
    /// doll's head. Its second page is the collection of cosmetics (<see cref="DMCollectionPage"/>), its third everyone in the room side by side (<see cref="DMLineupView"/>). Tried on in the dressing room (<see cref="DMDressingRoom"/>), which it fades in to.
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
        readonly VisualElement screen;
        readonly VisualElement panel;
        readonly VisualElement clothes;
        readonly VisualElement cosmetics;
        readonly Button clothesTab;
        readonly Button cosmeticsTab;
        readonly Button lineupTab;
        readonly DMCollectionPage collection;
        float fadeLeft;
        int picked;
        DMLook? shown;
        bool typing;

        public DMOutfitView(VisualElement screen, Action close)
        {
            this.screen = screen.Q("outfit-screen");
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
            panel = screen.Q("outfit-panel");
            clothes = screen.Q("outfit-clothes");
            cosmetics = screen.Q("outfit-cosmetics");
            clothesTab = HookButton(screen, "outfit-clothes-tab", () => Show(DMOutfitPage.Clothes));
            cosmeticsTab = HookButton(screen, "outfit-cosmetics-tab", () => Show(DMOutfitPage.Cosmetics));
            lineupTab = HookButton(screen, "outfit-lineup-tab", () => Show(DMOutfitPage.Lineup));
            Lineup = new DMLineupView(screen);
            HookButton(screen, "outfit-bare", DMCollection.TakeAllOff);
            collection = screen.Q<DMCollectionPage>();
            collection.Filled += ShowCount;
        }

        Row Hook(VisualElement screen, string name, Action<int> step, Func<DMLook, string> text)
        {
            var row = new Row { Root = screen.Q(name + "-row"), Value = screen.Q<Label>(name + "-name"), Step = step, Text = text };
            HookButton(screen, name + "-prev", () => Turn(row, -1));
            HookButton(screen, name + "-next", () => Turn(row, 1));
            return row;
        }

        static Button HookButton(VisualElement screen, string name, Action action)
        {
            Button button = screen.Q<Button>(name);
            if (button == null)
            {
                Debug.LogWarning($"[DreamMovers] outfit screen: button '{name}' is missing");
                return null;
            }
            // No focus, so Enter and the keys below always mean the same thing.
            button.focusable = false;
            button.clicked += action;
            return button;
        }

        void Turn(Row row, int step)
        {
            picked = Array.IndexOf(rows, row);
            row.Step(step);
        }

        /// <summary>The name field has the keyboard.</summary>
        public bool IsTyping => typing;

        public DMOutfitPage Page { get; private set; }

        public DMLineupView Lineup { get; }

        public DMCollectionPage Collection => collection;

        public void Show(DMOutfitPage page)
        {
            TakeName();
            Page = page;
            clothes.style.display = page == DMOutfitPage.Clothes ? DisplayStyle.Flex : DisplayStyle.None;
            cosmetics.style.display = page == DMOutfitPage.Cosmetics ? DisplayStyle.Flex : DisplayStyle.None;
            Lineup.SetOn(page == DMOutfitPage.Lineup);
            panel.EnableInClassList("outfit-panel--cosmetics", page == DMOutfitPage.Cosmetics);
            screen.EnableInClassList("outfit-screen--lineup", page == DMOutfitPage.Lineup);
            clothesTab.EnableInClassList("tab--selected", page == DMOutfitPage.Clothes);
            cosmeticsTab.EnableInClassList("tab--selected", page == DMOutfitPage.Cosmetics);
            lineupTab.EnableInClassList("tab--selected", page == DMOutfitPage.Lineup);
            // Alone there is nobody to stand beside.
            lineupTab.style.display = DMSession.IsSolo ? DisplayStyle.None : DisplayStyle.Flex;
            if (page == DMOutfitPage.Cosmetics)
            {
                collection.Show();
            }
            else
            {
                collection.Hide();
            }
            ShowCount();
        }

        void ShowCount()
        {
            int fresh = DMCollection.FreshCount;
            cosmeticsTab.text = fresh > 0 ? $"장식품 {DMCollectionPage.CountText} · 새것 {fresh}" : $"장식품 {DMCollectionPage.CountText}";
        }

        /// <summary>The screen just opened: start from black, as stepping into the dressing room.</summary>
        public void Open()
        {
            typing = false;
            shown = null;
            Show(DMOutfitPage.Clothes);
            nameField?.SetValueWithoutNotify(DMSettings.Current.EnsureNickname());
            fadeLeft = FadeSeconds;
            if (fade != null)
            {
                fade.style.opacity = 1f;
            }
        }

        /// <summary>The screen closes: a name still being typed counts.</summary>
        public void Close()
        {
            TakeName();
            collection.Hide();
        }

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
            collection.Tick();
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
            if (keyboard.tabKey.wasPressedThisFrame)
            {
                int pages = DMSession.IsSolo ? (int)DMOutfitPage.Lineup : (int)DMOutfitPage.Lineup + 1;
                Show((DMOutfitPage)DMMyLook.Wrap((int)Page + 1, pages));
            }
            else if (Page == DMOutfitPage.Lineup)
            {
                bool left = keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame;
                bool right = keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame;
                if (left != right)
                {
                    DMMyLook.Step(left ? -1 : 1, 0, 0);
                }
            }
            else if (Page == DMOutfitPage.Cosmetics)
            {
                bool left = keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame;
                bool right = keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame;
                if (left != right)
                {
                    collection.StepTab(left ? -1 : 1);
                }
            }
            else if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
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
