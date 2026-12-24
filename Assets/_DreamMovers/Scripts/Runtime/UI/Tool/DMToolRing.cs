using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>A ring that fills clockwise from the top, for around the crosshair. Usable in UI Builder.</summary>
    [UxmlElement]
    public partial class DMToolRing : VisualElement
    {
        static readonly Color Track = new Color(0.16f, 0.11f, 0.13f, 0.45f);

        float value;
        float radius = 24f;
        float width = 4f;
        Color color = Color.white;

        public DMToolRing()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        /// <summary>How full it is (0..1).</summary>
        public float Value => value;
        public Color Color => color;

        public void Set(float newValue, float newRadius, float newWidth, Color newColor)
        {
            newValue = Mathf.Clamp01(newValue);
            if (Mathf.Approximately(value, newValue) && Mathf.Approximately(radius, newRadius) && Mathf.Approximately(width, newWidth) && color == newColor)
            {
                return;
            }
            value = newValue;
            radius = newRadius;
            width = newWidth;
            color = newColor;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            Vector2 center = layout.size * 0.5f;
            painter.lineWidth = width + 2f;
            painter.strokeColor = Track;
            painter.BeginPath();
            painter.Arc(center, radius, 0f, 360f);
            painter.Stroke();
            if (value <= 0f)
            {
                return;
            }
            painter.lineWidth = width;
            painter.strokeColor = color;
            painter.BeginPath();
            painter.Arc(center, radius, -90f, -90f + 360f * value);
            painter.Stroke();
        }
    }
}
