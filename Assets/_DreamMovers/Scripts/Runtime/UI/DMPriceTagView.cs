using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>One floating tag from UI_PriceTag.uxml. Reused for whatever antique is near; rewritten only on a change.</summary>
    public class DMPriceTagView
    {
        readonly VisualElement tag;
        readonly VisualElement box;
        readonly Label text;
        readonly Label cracks;
        DMValuable item;
        int value;
        int crackCount;
        bool visible = true;
        bool wanted;

        /// <summary>What it hangs over now; null while hidden.</summary>
        public DMValuable Item => item;

        /// <summary>Nothing to read on it: an antique whose worth is not told, and nobody asked for.</summary>
        public static bool IsBlank(DMValuable item, bool wanted) => !wanted && item.ShowsPrice && DMWorth.InDream == DMWorthShown.Hidden;

        public DMPriceTagView(VisualTreeAsset layout, VisualElement layer)
        {
            tag = DMScreenTexts.Make(layout);
            tag.style.position = Position.Absolute;
            tag.style.left = 0f;
            tag.style.top = 0f;
            tag.pickingMode = PickingMode.Ignore;
            tag.usageHints = UsageHints.DynamicTransform;
            tag.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            box = tag.Q("tag");
            text = tag.Q<Label>("tag-text");
            cracks = tag.Q<Label>("tag-cracks");
            layer.Add(tag);
        }

        /// <param name="newWanted">The dream asks for it: with its name and a star.</param>
        public void Set(DMValuable newItem, bool newWanted)
        {
            if (!visible)
            {
                visible = true;
                tag.style.display = DisplayStyle.Flex;
            }
            if (item == newItem && value == newItem.CurrentValue && crackCount == newItem.Cracks && wanted == newWanted)
            {
                return;
            }
            item = newItem;
            value = newItem.CurrentValue;
            crackCount = newItem.Cracks;
            wanted = newWanted;
            bool priced = newItem.ShowsPrice;
            text.text = wanted ? $"★ {newItem.Title}  {DMWorth.Of(newItem)}".TrimEnd() : priced ? DMWorth.Of(newItem) : DMText.Of(newItem.DisplayName);
            // One stitch per crack.
            cracks.text = new string('×', Mathf.Min(crackCount, 9));
            cracks.style.display = crackCount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            tag.EnableInClassList("tag--hurt", crackCount > 0);
            tag.EnableInClassList("tag--name", !priced);
            tag.EnableInClassList("tag--wanted", wanted);
        }

        /// <param name="at">Panel coordinates of the point it hangs over.</param>
        /// <param name="keepOff">Not seen while any part of it would lie there; it keeps its size meanwhile.</param>
        public void MoveTo(Vector2 at, Rect keepOff)
        {
            tag.style.translate = new Translate(at.x, at.y);
            // The style sheet hangs it over the point, by its bottom middle.
            Vector2 size = box.layout.size;
            bool covered = keepOff.Overlaps(new Rect(at.x - size.x * 0.5f, at.y - size.y, size.x, size.y));
            tag.style.visibility = covered ? Visibility.Hidden : Visibility.Visible;
        }

        public void Hide()
        {
            if (visible)
            {
                visible = false;
                tag.style.display = DisplayStyle.None;
            }
            item = null;
        }
    }
}
