using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The slices of a wheel with a hole in the middle; the first is at the top. Colors from USS: --wheel-color,
    /// --wheel-chosen-color. Usable in UI Builder.
    /// </summary>
    [UxmlElement]
    public partial class DMWheelRing : VisualElement
    {
        static readonly CustomStyleProperty<Color> SliceColor = new CustomStyleProperty<Color>("--wheel-color");
        static readonly CustomStyleProperty<Color> ChosenColor = new CustomStyleProperty<Color>("--wheel-chosen-color");

        /// <summary>The hole, as a share of the radius.</summary>
        public const float Hole = 0.42f;
        /// <summary>Between two slices (px).</summary>
        const float Gap = 6f;

        Color slice = new Color(0.08f, 0.05f, 0.11f, 0.74f);
        Color chosenSlice = Color.yellow;
        int count = 8;
        int chosen = -1;

        public DMWheelRing()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(OnStyle);
        }

        /// <param name="newChosen">-1 for none.</param>
        public void Set(int newCount, int newChosen)
        {
            if (count != newCount || chosen != newChosen)
            {
                count = newCount;
                chosen = newChosen;
                MarkDirtyRepaint();
            }
        }

        void OnStyle(CustomStyleResolvedEvent e)
        {
            if (e.customStyle.TryGetValue(SliceColor, out Color color))
            {
                slice = color;
            }
            if (e.customStyle.TryGetValue(ChosenColor, out color))
            {
                chosenSlice = color;
            }
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            Vector2 center = layout.size * 0.5f;
            float outer = Mathf.Min(center.x, center.y);
            float inner = outer * Hole;
            float step = 360f / Mathf.Max(1, count);
            for (int i = 0; i < count; i++)
            {
                // The same gap at the rim and at the hole.
                float middle = i * step - 90f;
                float farHalf = step * 0.5f - Gap * 0.5f / outer * Mathf.Rad2Deg;
                float nearHalf = step * 0.5f - Gap * 0.5f / inner * Mathf.Rad2Deg;
                painter.fillColor = i == chosen ? chosenSlice : slice;
                painter.BeginPath();
                painter.Arc(center, outer, middle - farHalf, middle + farHalf);
                painter.Arc(center, inner, middle + nearHalf, middle - nearHalf, ArcDirection.CounterClockwise);
                painter.ClosePath();
                painter.Fill();
            }
        }
    }
}
