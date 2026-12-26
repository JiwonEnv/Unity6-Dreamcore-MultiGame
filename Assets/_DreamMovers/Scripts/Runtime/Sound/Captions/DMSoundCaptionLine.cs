using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>One caption: what is heard, and an arrow to the side it comes from (up is ahead). Styles: UI_Friends.uss, "caption".</summary>
    public class DMSoundCaptionLine : VisualElement
    {
        readonly VisualElement arrow = new VisualElement();
        Vector3 at;
        float heardAt;

        public DMSound Sound { get; }
        public float Age => Time.time - heardAt;
        /// <summary>Degrees to the right of straight ahead.</summary>
        public float Side { get; private set; }

        public DMSoundCaptionLine(DMSound sound)
        {
            Sound = sound;
            AddToClassList("caption");
            EnableInClassList("caption--danger", sound.captionDanger);
            arrow.AddToClassList("caption-arrow");
            arrow.generateVisualContent += Draw;
            arrow.style.visibility = sound.flat ? Visibility.Hidden : Visibility.Visible;
            var text = new Label(DMText.Of(sound.caption));
            text.AddToClassList("caption-text");
            Add(arrow);
            Add(text);
            foreach (VisualElement element in new[] { this, arrow, text })
            {
                element.pickingMode = PickingMode.Ignore;
            }
        }

        public void HeardAt(Vector3 place)
        {
            at = place;
            heardAt = Time.time;
        }

        public void Turn(Transform view)
        {
            Vector3 to = Vector3.ProjectOnPlane(at - view.position, Vector3.up);
            Vector3 ahead = Vector3.ProjectOnPlane(view.forward, Vector3.up);
            Side = Vector3.SignedAngle(ahead, to, Vector3.up);
            arrow.style.rotate = new Rotate(Angle.Degrees(Side));
        }

        /// <summary>Pointing up, in the color of the text.</summary>
        void Draw(MeshGenerationContext context)
        {
            Rect box = arrow.contentRect;
            Painter2D painter = context.painter2D;
            painter.fillColor = arrow.resolvedStyle.color;
            painter.BeginPath();
            painter.MoveTo(new Vector2(box.center.x, box.yMin));
            painter.LineTo(new Vector2(box.xMax, box.yMax));
            painter.LineTo(new Vector2(box.center.x, box.yMin + box.height * 0.72f));
            painter.LineTo(new Vector2(box.xMin, box.yMax));
            painter.ClosePath();
            painter.Fill();
        }
    }
}
