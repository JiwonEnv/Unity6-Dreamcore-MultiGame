using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Around the crosshair: a bow toward every monster that is noticing this player, filling up from its middle until it has.
    /// The mark over a monster's head tells that it notices someone; this tells whom, and where from when it stands behind.
    /// The element's size, the thickness and the colors are in UI_Prompt.uss; the switch is <see cref="DMSettings.noticeRing"/>.
    /// </summary>
    [UxmlElement]
    public partial class DMNoticeRing : VisualElement
    {
        /// <summary>How wide a full bow is (degrees).</summary>
        const float Width = 44f;
        /// <summary>Below this nothing shows: a glance in passing.</summary>
        const float Least = 0.05f;

        static readonly CustomStyleProperty<Color> TrackColor = new CustomStyleProperty<Color>("--notice-track");
        static readonly CustomStyleProperty<Color> FillColor = new CustomStyleProperty<Color>("--notice-fill");
        static readonly CustomStyleProperty<Color> AlarmColor = new CustomStyleProperty<Color>("--notice-alarm");
        static readonly CustomStyleProperty<float> Thickness = new CustomStyleProperty<float>("--notice-thickness");

        readonly struct Bow
        {
            /// <summary>Degrees clockwise from straight ahead.</summary>
            public readonly float Turn;
            public readonly float Level;

            public Bow(float turn, float level)
            {
                Turn = turn;
                Level = level;
            }
        }

        readonly List<Bow> bows = new List<Bow>();
        Color track;
        Color fill;
        Color alarm;
        float thickness = 8f;

        /// <summary>How many monsters it points at now.</summary>
        public int Count => bows.Count;

        /// <summary>Degrees clockwise from straight ahead of the one that has noticed most, or null.</summary>
        public float? Turn
        {
            get
            {
                float? turn = null;
                float most = 0f;
                foreach (Bow bow in bows)
                {
                    if (bow.Level > most)
                    {
                        most = bow.Level;
                        turn = bow.Turn;
                    }
                }
                return turn;
            }
        }

        public DMNoticeRing()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(OnStyle);
        }

        void OnStyle(CustomStyleResolvedEvent e)
        {
            e.customStyle.TryGetValue(TrackColor, out track);
            e.customStyle.TryGetValue(FillColor, out fill);
            e.customStyle.TryGetValue(AlarmColor, out alarm);
            if (e.customStyle.TryGetValue(Thickness, out float wanted))
            {
                thickness = wanted;
            }
            MarkDirtyRepaint();
        }

        public void Begin()
        {
            if (bows.Count > 0)
            {
                bows.Clear();
                MarkDirtyRepaint();
            }
        }

        /// <param name="level">0..1, how close it is to having noticed this player.</param>
        public void Point(Transform view, Vector3 at, float level)
        {
            if (level < Least)
            {
                return;
            }
            Vector3 toward = at - view.position;
            Vector3 ahead = view.forward;
            toward.y = 0f;
            ahead.y = 0f;
            bows.Add(new Bow(Vector3.SignedAngle(ahead, toward, Vector3.up), Mathf.Clamp01(level)));
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            Vector2 center = contentRect.center;
            float radius = Mathf.Min(contentRect.width, contentRect.height) * 0.5f - thickness;
            if (radius <= 0f)
            {
                return;
            }
            Painter2D painter = context.painter2D;
            painter.lineCap = LineCap.Round;
            foreach (Bow bow in bows)
            {
                // Up on the screen is straight ahead.
                float middle = bow.Turn - 90f;
                Stroke(painter, center, radius, middle, Width, track, thickness + 4f);
                Stroke(painter, center, radius, middle, Width * bow.Level, bow.Level >= 1f ? alarm : fill, thickness);
            }
        }

        static void Stroke(Painter2D painter, Vector2 center, float radius, float middle, float width, Color color, float thick)
        {
            painter.strokeColor = color;
            painter.lineWidth = thick;
            painter.BeginPath();
            painter.Arc(center, radius, middle - width * 0.5f, middle + width * 0.5f);
            painter.Stroke();
        }
    }
}
