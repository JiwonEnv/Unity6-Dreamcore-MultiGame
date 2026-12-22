using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The two things this player took along, in the lower right corner with their keys. On the GameState prefab; layout
    /// UI_Equipment.uxml, elements by name.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class DMEquipmentHud : MonoBehaviour
    {
        const float RefreshSeconds = 0.1f;

        readonly Label[] slots = new Label[DMLoadout.Slots];
        VisualElement root;
        float nextRefresh;

        /// <summary>The line of a slot as it is shown, or null when it is hidden (tests).</summary>
        public string Line(int slot) => root.style.display == DisplayStyle.None || slots[slot].style.display == DisplayStyle.None ? null : slots[slot].text;

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.style.unityFontDefinition = FontDefinition.FromFont(DMHud.KoreanFont);
            root.pickingMode = PickingMode.Ignore;
            root.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = root.Q<Label>($"equipment-{i}");
            }
            root.style.display = DisplayStyle.None;
        }

        void Update()
        {
            if (Time.unscaledTime < nextRefresh)
            {
                return;
            }
            nextRefresh = Time.unscaledTime + RefreshSeconds;
            DMDoll doll = DMDoll.Local;
            DMLoadouts loadouts = DMLoadouts.Instance;
            bool menu = DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current != DMOutGameScreen.None;
            bool visible = doll != null && doll.Equipment != null && loadouts != null && !menu && !DMOutGameUI.CoversScreen && !DMStationScreens.IsAnyOpen
                && !loadouts.Of(doll.OwnerClientId).IsEmpty;
            root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible)
            {
                return;
            }
            DMLoadout loadout = loadouts.Of(doll.OwnerClientId);
            for (int slot = 0; slot < slots.Length; slot++)
            {
                DMEquipmentData item = doll.Equipment.Item(slot);
                slots[slot].style.display = item != null ? DisplayStyle.Flex : DisplayStyle.None;
                if (item == null)
                {
                    continue;
                }
                bool used = loadout.IsUsed(slot);
                bool on = item.effect != null && item.effect.IsOn(doll.Equipment);
                string text = item.effect == null || item.effect.IsWorn ? $"{item.displayName}  (착용)"
                    : used ? $"{item.displayName}  (다 씀)"
                    : $"{(slot == 0 ? DMControls.UseFirst : DMControls.UseSecond).GetBindingDisplayString()}  {item.displayName}{(on ? "  (켜짐)" : "")}";
                if (slots[slot].text != text)
                {
                    slots[slot].text = text;
                }
                slots[slot].EnableInClassList("equipment-slot--used", used);
                slots[slot].EnableInClassList("equipment-slot--on", on);
            }
        }
    }
}
