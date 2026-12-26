using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The wheel of emotes: up while its key is held, pushed toward one with the mouse or the right stick, done when the key is let go
    /// (in the middle: nothing). On the GameState prefab, so it works between dreams, too; layout UI_Emotes.uxml,
    /// elements by name.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class DMEmoteWheel : MonoBehaviour
    {
        /// <summary>The words stand this far out, as a share of the radius: the middle of a slice.</summary>
        const float WordsAt = (1f + DMWheelRing.Hole) * 0.5f;

        readonly DMWheelPick pick = new DMWheelPick();
        readonly List<VisualElement> slots = new List<VisualElement>();
        VisualElement root;
        VisualElement wheel;
        DMWheelRing ring;
        VisualElement names;
        Label middle;
        DMEmoteSet shown;
        int chosen = -1;
        bool wasScripted;

        public static DMEmoteWheel Instance { get; private set; }
        /// <summary>The mouse belongs to the wheel now.</summary>
        public static bool IsOpen { get; private set; }

        /// <summary>Tests: held open and pushed this way (mouse px); null lets go.</summary>
        public Vector2? Scripted { get; set; }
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
            shown = null;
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
            DMDollEmote emote = DMDoll.Local != null ? DMDoll.Local.Emote : null;
            bool allowed = emote != null && emote.Set != null && !DMDoll.Local.IsHiding && !DMOutGameUI.BlocksGameInput
                && (scripted || (UnityEngine.Cursor.lockState == CursorLockMode.Locked && Application.isFocused));
            bool held = Scripted.HasValue || DMControls.Emote.IsPressed();
            wasScripted = Scripted.HasValue;
            if (!IsOpen)
            {
                if (allowed && (Scripted.HasValue || DMControls.Emote.WasPressedThisFrame()))
                {
                    Open(emote.Set);
                }
                return;
            }
            if (DMLastInput.IsPad && DMControls.Crouch.WasPressedThisFrame())
            {
                // A stick cannot go back to the middle to choose nothing.
                Close();
                return;
            }
            if (allowed && held)
            {
                if (Scripted.HasValue)
                {
                    pick.Reset();
                }
                pick.Push(Scripted ?? DMControls.Look.ReadValue<Vector2>());
                pick.Point(DMControls.LookStick.ReadValue<Vector2>());
                Choose(pick.Slot(shown.emotes.Count));
                return;
            }
            // Let go does it; a menu coming up or getting caught does not.
            if (allowed)
            {
                emote.Play(chosen);
            }
            Close();
        }

        void Open(DMEmoteSet set)
        {
            IsOpen = true;
            pick.Reset();
            if (shown != set)
            {
                shown = set;
                Fill();
            }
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
            for (int i = 0; i < shown.emotes.Count; i++)
            {
                DMEmote emote = shown.emotes[i];
                var slot = new VisualElement { pickingMode = PickingMode.Ignore };
                slot.AddToClassList("emote-slot");
                if (emote != null && emote.icon != null)
                {
                    var icon = new VisualElement { pickingMode = PickingMode.Ignore };
                    icon.AddToClassList("emote-icon");
                    icon.style.backgroundImage = emote.icon;
                    slot.Add(icon);
                }
                var name = new Label(emote != null ? DMText.Of(emote.displayName) : DMText.Of("비어 있음")) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("emote-name");
                slot.Add(name);
                slot.EnableInClassList("emote-slot--empty", emote == null);
                // Around the middle, in shares of the wheel's size: it may be smaller on a small screen.
                float angle = i * 2f * Mathf.PI / shown.emotes.Count;
                slot.style.left = Length.Percent(50f + 50f * WordsAt * Mathf.Sin(angle));
                slot.style.top = Length.Percent(50f - 50f * WordsAt * Mathf.Cos(angle));
                names.Add(slot);
                slots.Add(slot);
            }
        }

        void Choose(int slot)
        {
            chosen = shown.At(slot) != null ? slot : -1;
            ring.Set(shown.emotes.Count, chosen);
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].EnableInClassList("emote-slot--chosen", i == chosen);
            }
            string words = chosen >= 0 ? DMText.Of(shown.At(chosen).displayName) : DMLastInput.IsPad ? DMText.With($"{DMControls.LookName}로 고르기\n{DMControls.KeyName(DMControls.Crouch)}: 그만두기") : DMText.Of("마우스로 고르기");
            if (middle.text != words)
            {
                middle.text = words;
            }
        }
    }
}
