using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The bar at the bottom middle: this player's pocket (<see cref="DMPocket"/>) and, beside it, the equipment taken along
    /// (<see cref="DMLoadouts"/>), each box with its key. What was just chosen says its name and keys over the bar for a
    /// moment. On the GameState prefab; layout UI_Hotbar.uxml, elements by name.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(UIDocument))]
    public class DMHotbar : MonoBehaviour
    {
        const float LineSeconds = 4f;
        const float KeysSeconds = 1f;

        readonly DMHotbarSlot[] equipment = new DMHotbarSlot[DMLoadout.Slots];
        DMHotbarSlot[] pocket = System.Array.Empty<DMHotbarSlot>();
        VisualElement root;
        VisualElement pocketRow;
        VisualElement equipmentRow;
        VisualElement line;
        Label lineName;
        DMKeyHints lineKeys;
        readonly List<DMKeyHint> hints = new List<DMKeyHint>();
        int shownSlot = DMPocket.None;
        DMValuable shownItem;
        float lineUntil;
        float nextKeys;
        bool padKeys;

        public static DMHotbar Instance { get; private set; }

        /// <summary>Where the bar begins, with the line over it (panel px from the top), or null while there is no bar.</summary>
        public float? Top => root != null && root.resolvedStyle.display != DisplayStyle.None && line.worldBound.height > 0f ? line.worldBound.yMin : (float?)null;

        /// <summary>A tag hanging over this point (panel px) would lie on the boxes.</summary>
        public bool Covers(Vector2 at)
        {
            const float aside = 40f;
            const float tagHeight = 36f;
            return Lies(pocketRow) || Lies(equipmentRow);

            bool Lies(VisualElement row)
            {
                Rect box = row.worldBound;
                return row.resolvedStyle.display != DisplayStyle.None && root.resolvedStyle.display != DisplayStyle.None
                    && at.x > box.xMin - aside && at.x < box.xMax + aside && at.y > box.yMin && at.y < box.yMax + tagHeight;
            }
        }

        /// <summary>The layout's root (tests).</summary>
        public VisualElement Root => root;
        public DMHotbarSlot Pocket(int slot) => pocket[slot];
        public DMHotbarSlot Equipment(int slot) => equipment[slot];
        public string Line => line.resolvedStyle.visibility == Visibility.Visible ? $"{lineName.text} · {lineKeys.Text}" : "";

        void OnEnable()
        {
            Instance = this;
            root = DMScreenScale.Attach(GetComponent<UIDocument>());
            pocketRow = root.Q("pocket");
            equipmentRow = root.Q("equipment");
            line = root.Q("hotbar-line");
            lineName = root.Q<Label>("hotbar-line-name");
            lineKeys = root.Q<DMKeyHints>("hotbar-line-keys");
            pocketRow.Clear();
            pocket = System.Array.Empty<DMHotbarSlot>();
            equipmentRow.Clear();
            for (int i = 0; i < equipment.Length; i++)
            {
                equipment[i] = new DMHotbarSlot();
                equipmentRow.Add(equipment[i]);
            }
            IgnoreMouse();
            root.style.display = DisplayStyle.None;
        }

        void OnDisable()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void IgnoreMouse()
        {
            root.pickingMode = PickingMode.Ignore;
            root.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
        }

        void LateUpdate()
        {
            DMDoll doll = DMDoll.Local;
            bool menu = DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current != DMOutGameScreen.None;
            bool visible = doll != null && !menu && !DMOutGameUI.CoversScreen && !DMStationScreens.IsAnyOpen && !DMToolHud.FillsView;
            bool dreaming = visible && doll.Pocket != null && DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing;
            DMLoadout loadout = visible && doll.Equipment != null && DMLoadouts.Instance != null ? DMLoadouts.Instance.Of(doll.OwnerClientId) : default;
            Show(root, dreaming || !loadout.IsEmpty);
            if (!dreaming && loadout.IsEmpty)
            {
                shownItem = null;
                return;
            }
            bool keysToo = Time.unscaledTime >= nextKeys || padKeys != DMLastInput.IsPad;
            if (keysToo)
            {
                // The keys can be changed in the settings.
                nextKeys = Time.unscaledTime + KeysSeconds;
                padKeys = DMLastInput.IsPad;
            }
            Show(pocketRow, dreaming);
            if (dreaming)
            {
                UpdatePocket(doll.Pocket, keysToo);
            }
            UpdateLine(dreaming ? doll.Pocket : null, keysToo);
            Show(equipmentRow, !loadout.IsEmpty);
            UpdateEquipment(doll.Equipment, loadout, keysToo);
        }

        void UpdatePocket(DMPocket from, bool keysToo)
        {
            if (pocket.Length != from.Count)
            {
                pocketRow.Clear();
                pocket = new DMHotbarSlot[from.Count];
                for (int i = 0; i < pocket.Length; i++)
                {
                    pocket[i] = new DMHotbarSlot();
                    pocketRow.Add(pocket[i]);
                }
                IgnoreMouse();
                keysToo = true;
            }
            int selected = from.Selected;
            for (int i = 0; i < pocket.Length; i++)
            {
                DMValuable item = from.Item(i);
                if (item == null)
                {
                    pocket[i].ShowNothing();
                }
                else if (item.TryGetComponent(out IDMToolHudSource tool) && tool.HudData != null)
                {
                    pocket[i].ShowTool(tool.HudData, DMText.Of(item.DisplayName), tool.HudState, item.TryGetComponent(out DMUses uses) && uses.IsLimited ? uses.Left : int.MaxValue);
                }
                else
                {
                    pocket[i].ShowAntique(item);
                }
                pocket[i].Select(i == selected);
                if (keysToo)
                {
                    pocket[i].SetKey(i < DMControls.PocketKeys ? DMControls.KeyName(DMControls.Pocket(i)) : "");
                }
            }
        }

        /// <summary>Name and keys of what just came into the hand.</summary>
        void UpdateLine(DMPocket from, bool keysToo)
        {
            int slot = from != null ? from.Selected : DMPocket.None;
            DMValuable item = from != null ? from.Item(slot) : null;
            if (item != shownItem || slot != shownSlot)
            {
                shownItem = item;
                shownSlot = slot;
                lineUntil = item != null ? Time.unscaledTime + LineSeconds : 0f;
                keysToo = true;
            }
            if (keysToo && item != null)
            {
                lineName.text = DMText.Of(item.DisplayName);
                hints.Clear();
                hints.Add(DMHandKeys.Use(item is IDMHandTool tool ? DMText.Of(tool.UseLabel) : DMText.Of("꺼내기")));
                hints.Add(DMHandKeys.Drop);
                lineKeys.Set(hints);
            }
            Visibility wanted = item != null && DMSettings.Current.showKeyHints && Time.unscaledTime < lineUntil ? Visibility.Visible : Visibility.Hidden;
            if (line.style.visibility != wanted)
            {
                line.style.visibility = wanted;
            }
        }

        void UpdateEquipment(DMDollEquipment gear, in DMLoadout loadout, bool keysToo)
        {
            for (int i = 0; i < equipment.Length; i++)
            {
                DMEquipmentData item = gear != null ? gear.Item(i) : null;
                Show(equipment[i], item != null);
                if (item == null)
                {
                    continue;
                }
                bool worn = item.effect == null || item.effect.IsWorn;
                equipment[i].ShowEquipment(item.icon, DMText.Of(item.displayName), loadout.IsUsed(i), !worn && item.effect.IsOn(gear));
                if (keysToo)
                {
                    equipment[i].SetKey(worn ? "" : DMControls.KeyName(i == 0 ? DMControls.UseFirst : DMControls.UseSecond));
                }
            }
        }

        static void Show(VisualElement element, bool visible)
        {
            DisplayStyle wanted = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (element.style.display != wanted)
            {
                element.style.display = wanted;
            }
        }
    }
}
