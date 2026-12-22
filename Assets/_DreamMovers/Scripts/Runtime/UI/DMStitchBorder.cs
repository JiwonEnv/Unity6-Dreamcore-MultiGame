using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// A box with a running stitch along its edge (UI Toolkit has no dashed borders). Color from USS:
    /// --dm-stitch-color. Usable in UI Builder under Project > DreamMovers.
    /// </summary>
    [UxmlElement]
    public partial class DMStitchBorder : VisualElement
    {
        static readonly CustomStyleProperty<Color> StitchColor = new CustomStyleProperty<Color>("--dm-stitch-color");

        const float Stitch = 9f;
        const float Gap = 6f;
        const float Width = 2f;

        Color color = new Color(0.75f, 0.63f, 0.55f);

        public DMStitchBorder()
        {
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(OnStyle);
        }

        void OnStyle(CustomStyleResolvedEvent e)
        {
            if (e.customStyle.TryGetValue(StitchColor, out Color value) && value != color)
            {
                color = value;
                MarkDirtyRepaint();
            }
        }

        void Draw(MeshGenerationContext context)
        {
            // Around the whole element, padding included.
            var box = new Rect(1f, 1f, layout.width - 2f, layout.height - 2f);
            if (box.width < Stitch || box.height < Stitch)
            {
                return;
            }
            Painter2D painter = context.painter2D;
            painter.strokeColor = color;
            painter.lineWidth = Width;
            painter.lineCap = LineCap.Round;
            painter.BeginPath();
            Seam(painter, new Vector2(box.xMin, box.yMin), new Vector2(box.xMax, box.yMin));
            Seam(painter, new Vector2(box.xMax, box.yMin), new Vector2(box.xMax, box.yMax));
            Seam(painter, new Vector2(box.xMax, box.yMax), new Vector2(box.xMin, box.yMax));
            Seam(painter, new Vector2(box.xMin, box.yMax), new Vector2(box.xMin, box.yMin));
            painter.Stroke();
        }

        /// <summary>Whole stitches only, spread evenly from corner to corner.</summary>
        static void Seam(Painter2D painter, Vector2 from, Vector2 to)
        {
            float length = Vector2.Distance(from, to);
            int count = Mathf.Max(1, Mathf.FloorToInt((length + Gap) / (Stitch + Gap)));
            float step = length / count;
            float stitch = step * Stitch / (Stitch + Gap);
            Vector2 along = (to - from) / length;
            for (int i = 0; i < count; i++)
            {
                Vector2 start = from + along * (i * step + (step - stitch) * 0.5f);
                painter.MoveTo(start);
                painter.LineTo(start + along * stitch);
            }
        }
    }
}
