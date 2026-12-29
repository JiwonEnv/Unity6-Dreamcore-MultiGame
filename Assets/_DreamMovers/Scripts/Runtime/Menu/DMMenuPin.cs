using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The pin in the chosen line of a <see cref="DMMenuLines"/>. For another line it is pulled out, and stuck in there after a
    /// moment; whoever runs over many lines only sees it in the last one. Pictures and way: ".menu-pin" in UI_OutGame.uss,
    /// times: UI_Motion.uss.
    /// </summary>
    public class DMMenuPin : VisualElement
    {
        const string Out = "menu-pin--out";
        static readonly CustomStyleProperty<float> Wait = new CustomStyleProperty<float>("--pin-wait");

        readonly IVisualElementScheduledItem sticking;
        DMMenuLine line;
        float waitMs;

        public bool IsIn => !ClassListContains(Out);

        public DMMenuPin()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("menu-pin");
            AddToClassList(Out);
            foreach (string part in new[] { "menu-pin-shadow", "menu-pin-needle" })
            {
                var layer = new VisualElement { pickingMode = PickingMode.Ignore };
                layer.AddToClassList(part);
                Add(layer);
            }
            sticking = schedule.Execute(Stick);
            sticking.Pause();
            RegisterCallback<CustomStyleResolvedEvent>(e => e.customStyle.TryGetValue(Wait, out waitMs));
            RegisterCallback<TransitionEndEvent>(OnArrived);
        }

        public void StickInto(DMMenuLine next)
        {
            if (next == line)
            {
                return;
            }
            if (line != null)
            {
                line.UnregisterCallback<GeometryChangedEvent>(OnLineMoved);
            }
            line = next;
            line.RegisterCallback<GeometryChangedEvent>(OnLineMoved);
            AddToClassList(Out);
            // Anew from here: a line that was only passed never gets it.
            sticking.ExecuteLater((long)waitMs);
        }

        void Stick()
        {
            Place();
            RemoveFromClassList(Out);
        }

        void OnLineMoved(GeometryChangedEvent _) => Follow();

        /// <summary>Its line has moved: along with it.</summary>
        public void Follow()
        {
            if (IsIn)
            {
                Place();
            }
        }

        /// <summary>Its point, the lower left corner, in the middle of the sewn-on button.</summary>
        void Place()
        {
            Vector2 point = line.PlaceForPin(parent);
            style.left = point.x;
            style.top = point.y - layout.height;
        }

        void OnArrived(TransitionEndEvent e)
        {
            if (e.target == this && IsIn && e.stylePropertyNames.Contains("translate"))
            {
                DMMotion.Swing(this);
            }
        }
    }
}
