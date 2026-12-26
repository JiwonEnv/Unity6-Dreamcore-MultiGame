using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The wheel: up while the key of one of its pages is held, pushed toward something with the mouse or the right stick, done when the
    /// key is let go (in the middle: nothing). On a gamepad, short of buttons, the shoulder buttons go from page to page.
    /// On the GameState prefab, so it works between dreams, too; layout UI_Emotes.uxml, elements by name. What there is to
    /// pick is in the pages (<see cref="IDMWheelPage"/>).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class DMWheel : MonoBehaviour
    {
        /// <summary>The words stand this far out, as a share of the radius: the middle of a slice.</summary>
        const float WordsAt = (1f + DMWheelRing.Hole) * 0.5f;

        readonly DMWheelPick pick = new DMWheelPick();
        readonly List<VisualElement> slots = new List<VisualElement>();
        readonly IDMWheelPage[] pages = { new DMEmotePage(), new DMTalkPage() };
        VisualElement root;
        VisualElement wheel;
        DMWheelRing ring;
        VisualElement names;
        Label middle;
        IDMWheelPage shown;
        /// <summary>The key that opened it, also after going to another page.</summary>
        InputAction key;
        int chosen = -1;
        bool wasScripted;

        public static DMWheel Instance { get; private set; }
        /// <summary>The mouse belongs to the wheel now.</summary>
        public static bool IsOpen { get; private set; }

        /// <summary>Tests: held open and pushed this way (mouse px); null lets go.</summary>
        public Vector2? Scripted { get; set; }
        /// <summary>Tests: which page <see cref="Scripted"/> opens.</summary>
        public int ScriptedPage { get; set; }
        /// <summary>The layout's root (tests).</summary>
        public VisualElement Root => root;

        void OnEnable()
        {
            Instance = this;
            root = DMScreenScale.Attach(GetComponent<UIDocument>());
            wheel = root.Q("emotes");
            ring = root.Q<DMWheelRing>();
            names = root.Q("emote-names");
            middle = root.Q<Label>("emote-chosen");
            root.pickingMode = PickingMode.Ignore;
            root.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            DMMotion.Hide(wheel);
        }

        void OnDisable()
        {
            IsOpen = false;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Update()
        {
            bool scripted = Scripted.HasValue || wasScripted;
            wasScripted = Scripted.HasValue;
            bool allowed = !DMOutGameUI.BlocksGameInput && !DMStationScreens.IsAnyOpen
                && (scripted || (UnityEngine.Cursor.lockState == CursorLockMode.Locked && Application.isFocused));
            if (!IsOpen)
            {
                if (allowed)
                {
                    LookForKey();
                }
                return;
            }
            if (DMLastInput.IsPad && DMControls.Crouch.WasPressedThisFrame())
            {
                // A stick cannot go back to the middle to choose nothing.
                Close();
                return;
            }
            allowed &= shown.IsUsable;
            if (allowed && (Scripted.HasValue || key.IsPressed()))
            {
                if (DMLastInput.IsPad && (DMControls.SlotNext.WasPressedThisFrame() || DMControls.SlotBack.WasPressedThisFrame()))
                {
                    Open(UsableAfter(shown));
                }
                if (Scripted.HasValue)
                {
                    pick.Reset();
                }
                pick.Push(Scripted ?? DMControls.Look.ReadValue<Vector2>());
                pick.Point(DMControls.LookStick.ReadValue<Vector2>());
                Choose(pick.Slot(shown.Count));
                return;
            }
            // Let go does it; a menu coming up or getting caught does not.
            if (allowed && chosen >= 0)
            {
                shown.Pick(chosen);
            }
            Close();
        }

        void LookForKey()
        {
            if (Scripted.HasValue)
            {
                key = pages[ScriptedPage].Key;
                Open(pages[ScriptedPage]);
                return;
            }
            foreach (IDMWheelPage page in pages)
            {
                if (page.Key.WasPressedThisFrame())
                {
                    key = page.Key;
                    // A gamepad has one button for all pages: someone caught has no body for an emote, but can still talk.
                    Open(page.IsUsable || !DMLastInput.IsPad ? page : UsableAfter(page));
                    return;
                }
            }
        }

        /// <summary>The next page with something to pick, or the same one.</summary>
        IDMWheelPage UsableAfter(IDMWheelPage page)
        {
            int at = System.Array.IndexOf(pages, page);
            for (int i = 1; i < pages.Length; i++)
            {
                if (pages[(at + i) % pages.Length].IsUsable)
                {
                    return pages[(at + i) % pages.Length];
                }
            }
            return page;
        }

        void Open(IDMWheelPage page)
        {
            if (!page.IsUsable)
            {
                return;
            }
            IsOpen = true;
            pick.Reset();
            shown = page;
            Fill();
            Choose(-1);
            DMMotion.Show(wheel, true);
        }

        void Close()
        {
            IsOpen = false;
            DMMotion.Show(wheel, false);
        }

        void Fill()
        {
            names.Clear();
            slots.Clear();
            for (int i = 0; i < shown.Count; i++)
            {
                string words = shown.NameOf(i);
                var slot = new VisualElement { pickingMode = PickingMode.Ignore };
                slot.AddToClassList("emote-slot");
                if (shown.IconOf(i) != null)
                {
                    var icon = new VisualElement { pickingMode = PickingMode.Ignore };
                    icon.AddToClassList("emote-icon");
                    icon.style.backgroundImage = shown.IconOf(i);
                    slot.Add(icon);
                }
                var name = new Label(WholeWords(words ?? DMText.Of("비어 있음"))) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("emote-name");
                slot.Add(name);
                slot.EnableInClassList("emote-slot--empty", words == null);
                // Around the middle, in shares of the wheel's size: it may be smaller on a small screen.
                float angle = i * 2f * Mathf.PI / shown.Count;
                slot.style.left = Length.Percent(50f + 50f * WordsAt * Mathf.Sin(angle));
                slot.style.top = Length.Percent(50f - 50f * WordsAt * Mathf.Cos(angle));
                names.Add(slot);
                slots.Add(slot);
            }
        }

        void Choose(int slot)
        {
            chosen = slot >= 0 && shown.NameOf(slot) != null ? slot : -1;
            ring.Set(shown.Count, chosen);
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].EnableInClassList("emote-slot--chosen", i == chosen);
            }
            string words = chosen >= 0 ? WholeWords(shown.NameOf(chosen)) : DMLastInput.IsPad ? PadHint() : DMText.Of("마우스로 고르기");
            if (middle.text != words)
            {
                middle.text = words;
            }
        }

        /// <summary>A new line only between words: Korean may break anywhere, and two letters alone read badly in a slice.</summary>
        static string WholeWords(string words) => "<nobr>" + words.Replace(" ", "</nobr> <nobr>") + "</nobr>";

        string PadHint()
        {
            string hint = DMText.With($"{DMControls.LookName}로 고르기\n{DMControls.KeyName(DMControls.Crouch)}: 그만두기");
            IDMWheelPage next = UsableAfter(shown);
            return next == shown ? hint : DMText.With($"{hint}\n{DMControls.KeyName(DMControls.SlotNext)}: {next.Title}");
        }
    }
}
