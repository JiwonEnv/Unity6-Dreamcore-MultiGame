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
        const long FrameMs = 16;

        Color color = new Color(0.75f, 0.63f, 0.55f);
        float sewingSince;
        IVisualElementScheduledItem sewing;

        /// <summary>How much of the way round is sewn, 0..1.</summary>
        public float Sewn { get; private set; } = 1f;
        /// <summary>A few more stitches.</summary>
        public event System.Action SewnOn;

        public DMStitchBorder()
        {
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(OnStyle);
        }

        /// <summary>Sews it anew, stitch by stitch. It takes the time of its style's transition-duration (none: at once).</summary>
        public void Sew()
        {
            sewingSince = Time.realtimeSinceStartup;
            sewing ??= schedule.Execute(SewOn).Every(FrameMs);
            sewing.Resume();
            SewOn();
        }

        void SewOn()
        {
            float seconds = 0f;
            foreach (TimeValue time in resolvedStyle.transitionDuration)
            {
                seconds = Mathf.Max(seconds, time.unit == TimeUnit.Second ? time.value : time.value / 1000f);
            }
            Sewn = seconds > 0f ? Mathf.Clamp01((Time.realtimeSinceStartup - sewingSince) / seconds) : 1f;
            if (Sewn >= 1f)
            {
                sewing.Pause();
            }
            MarkDirtyRepaint();
            SewnOn?.Invoke();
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
            int left = Mathf.CeilToInt(Sewn * 2 * (Count(box.width) + Count(box.height)));
            Seam(painter, new Vector2(box.xMin, box.yMin), new Vector2(box.xMax, box.yMin), ref left);
            Seam(painter, new Vector2(box.xMax, box.yMin), new Vector2(box.xMax, box.yMax), ref left);
            Seam(painter, new Vector2(box.xMax, box.yMax), new Vector2(box.xMin, box.yMax), ref left);
            Seam(painter, new Vector2(box.xMin, box.yMax), new Vector2(box.xMin, box.yMin), ref left);
            painter.Stroke();
        }

        static int Count(float length) => Mathf.Max(1, Mathf.FloorToInt((length + Gap) / (Stitch + Gap)));

        /// <summary>Whole stitches only, spread evenly from corner to corner, as long as there are some left.</summary>
        static void Seam(Painter2D painter, Vector2 from, Vector2 to, ref int left)
        {
            float length = Vector2.Distance(from, to);
            int count = Count(length);
            float step = length / count;
            float stitch = step * Stitch / (Stitch + Gap);
            Vector2 along = (to - from) / length;
            for (int i = 0; i < count && left > 0; i++, left--)
            {
                Vector2 start = from + along * (i * step + (step - stitch) * 0.5f);
                painter.MoveTo(start);
                painter.LineTo(start + along * stitch);
            }
        }
    }
}
