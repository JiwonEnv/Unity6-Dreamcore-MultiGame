using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>One floating tag from UI_PriceTag.uxml. Reused for whatever antique is near; rewritten only on a change.</summary>
    public class DMPriceTagView
    {
        readonly VisualElement tag;
        readonly Label text;
        readonly Label cracks;
        DMValuable item;
        int value;
        int crackCount;
        bool visible = true;

        public DMPriceTagView(VisualTreeAsset layout, VisualElement layer)
        {
            tag = layout.Instantiate();
            tag.style.position = Position.Absolute;
            tag.style.left = 0f;
            tag.style.top = 0f;
            tag.pickingMode = PickingMode.Ignore;
            tag.usageHints = UsageHints.DynamicTransform;
            tag.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            text = tag.Q<Label>("tag-text");
            cracks = tag.Q<Label>("tag-cracks");
            layer.Add(tag);
        }

        public void Set(DMValuable newItem)
        {
            if (!visible)
            {
                visible = true;
                tag.style.display = DisplayStyle.Flex;
            }
            if (item == newItem && value == newItem.CurrentValue && crackCount == newItem.Cracks)
            {
                return;
            }
            item = newItem;
            value = newItem.CurrentValue;
            crackCount = newItem.Cracks;
            bool priced = newItem.ShowsPrice && !(newItem is DMCottonBall);
            text.text = priced ? value.ToString("N0") : newItem.DisplayName;
            // One stitch per crack.
            cracks.text = new string('×', Mathf.Min(crackCount, 9));
            cracks.style.display = crackCount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            tag.EnableInClassList("tag--hurt", crackCount > 0);
            tag.EnableInClassList("tag--name", !priced);
        }

        /// <summary>Panel coordinates of the point it hangs over.</summary>
        public void MoveTo(Vector2 at) => tag.style.translate = new Translate(at.x, at.y);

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
