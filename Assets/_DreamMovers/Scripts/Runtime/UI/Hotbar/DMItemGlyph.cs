using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>A flat drawing of an antique for a slot: its shape and color, with a line for every crack.</summary>
    [UxmlElement]
    public partial class DMItemGlyph : VisualElement
    {
        static readonly Color Ink = new Color(0.23f, 0.16f, 0.18f);

        DMShape shape;
        Vector3 size = Vector3.one;
        Color color = Color.white;
        int cracks;

        public DMItemGlyph()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Set(DMValuable item)
        {
            DMValuableSpec look = item.CurrentSpec;
            if (shape == look.Shape && size == look.Size && color == look.Tint && cracks == item.Cracks)
            {
                return;
            }
            shape = look.Shape;
            size = look.Size;
            color = look.Tint;
            cracks = item.Cracks;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            // As wide and tall as the thing is, the longer way filling the box.
            Rect box = contentRect;
            float wide = Mathf.Max(size.x, size.z, 0.01f);
            float tall = Mathf.Max(size.y, 0.01f);
            float scale = (Mathf.Min(box.width, box.height) - 4f) / Mathf.Max(wide, tall);
            Vector2 half = new Vector2(Mathf.Max(wide * scale, 14f), Mathf.Max(tall * scale, 14f)) * 0.5f;
            Vector2 middle = box.center;
            Painter2D painter = context.painter2D;
            painter.fillColor = new Color(color.r, color.g, color.b, 1f);
            painter.strokeColor = Ink;
            painter.lineWidth = 3f;
            painter.lineJoin = LineJoin.Round;
            painter.BeginPath();
            Outline(painter, middle, half);
            painter.ClosePath();
            painter.Fill();
            painter.Stroke();
            painter.lineWidth = 2.5f;
            for (int i = 0; i < Mathf.Min(cracks, 4); i++)
            {
                // Down from the upper edge, side by side.
                float x = middle.x + half.x * (-0.45f + 0.35f * i);
                painter.BeginPath();
                painter.MoveTo(new Vector2(x, middle.y - half.y * 0.6f));
                painter.LineTo(new Vector2(x + 5f, middle.y - half.y * 0.15f));
                painter.LineTo(new Vector2(x - 2f, middle.y + half.y * 0.1f));
                painter.LineTo(new Vector2(x + 4f, middle.y + half.y * 0.55f));
                painter.Stroke();
            }
        }

        void Outline(Painter2D painter, Vector2 middle, Vector2 half)
        {
            switch (shape)
            {
                case DMShape.Sphere:
                    for (int i = 0; i < 24; i++)
                    {
                        float angle = i * Mathf.PI / 12f;
                        Vector2 at = middle + new Vector2(Mathf.Cos(angle) * half.x, Mathf.Sin(angle) * half.y);
                        if (i == 0)
                        {
                            painter.MoveTo(at);
                        }
                        else
                        {
                            painter.LineTo(at);
                        }
                    }
                    break;
                case DMShape.Cone:
                    painter.MoveTo(middle + new Vector2(0f, -half.y));
                    painter.LineTo(middle + half);
                    painter.LineTo(middle + new Vector2(-half.x, half.y));
                    break;
                default:
                    // Round things a little narrower at the foot, like a cup.
                    float foot = shape == DMShape.Cube ? half.x : half.x * 0.8f;
                    painter.MoveTo(middle - half);
                    painter.LineTo(middle + new Vector2(half.x, -half.y));
                    painter.LineTo(middle + new Vector2(foot, half.y));
                    painter.LineTo(middle + new Vector2(-foot, half.y));
                    break;
            }
        }
    }
}
