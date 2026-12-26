using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// One mark: a small diamond on the spot, over it what it is, who points and how far. A spot that is out of sight keeps
    /// its mark at the edge of the screen, on the side to turn to. Styles: UI_Friends.uss, "point".
    /// </summary>
    public class DMPointMark : VisualElement
    {
        /// <summary>The middle part of the screen it stays in; along the edges the tasks, the pocket and the news have their places.</summary>
        static readonly Rect Part = Rect.MinMaxRect(0.1f, 0.2f, 0.9f, 0.78f);

        readonly Label title = new Label();
        readonly Label from = new Label();
        DMPointed shown;
        string shownWho;
        int shownMeters = -1;

        public DMPointMark()
        {
            usageHints = UsageHints.DynamicTransform;
            AddToClassList("point");
            var box = new VisualElement();
            box.AddToClassList("point-box");
            title.AddToClassList("point-title");
            from.AddToClassList("point-from");
            var spot = new VisualElement();
            spot.AddToClassList("point-spot");
            box.Add(title);
            box.Add(from);
            Add(box);
            Add(spot);
            foreach (VisualElement element in new[] { this, box, title, from, spot })
            {
                element.pickingMode = PickingMode.Ignore;
            }
        }

        /// <param name="who">Who points; empty for this player.</param>
        public void Show(DMPointed pointed, string who, DMPointSettings settings, Camera view)
        {
            style.display = DisplayStyle.Flex;
            int meters = Mathf.RoundToInt(Vector3.Distance(view.transform.position, pointed.Position));
            if (pointed != shown)
            {
                shown = pointed;
                title.text = pointed.Name;
                EnableInClassList("point--danger", pointed.IsDanger);
                DMMotion.Pop(this);
            }
            if (meters != shownMeters || who != shownWho)
            {
                shownMeters = meters;
                shownWho = who;
                from.text = who.Length > 0 ? DMText.With($"{who}  ·  {meters}m") : DMText.With($"{meters}m");
            }
            style.opacity = Mathf.Clamp01((settings.seconds - (Time.time - pointed.StartedAt)) / settings.fade);
            Vector2 at = Place(pointed.Position, view, out bool outside);
            EnableInClassList("point--outside", outside);
            style.translate = new Translate(at.x, at.y);
        }

        Vector2 Place(Vector3 position, Camera view, out bool outside)
        {
            Vector3 seen = view.WorldToViewportPoint(position);
            var at = new Vector2(seen.x, 1f - seen.y);
            if (seen.z < 0.05f)
            {
                // Behind: everything is mirrored there. To the side it is on, never in the middle.
                Vector3 local = view.transform.InverseTransformPoint(position);
                at = new Vector2(local.x < 0f ? Part.xMin : Part.xMax, 0.5f);
                outside = true;
            }
            else
            {
                outside = !Part.Contains(at);
                at = Vector2.Min(Vector2.Max(at, Part.min), Part.max);
            }
            Rect screen = panel.visualTree.layout;
            return new Vector2(at.x * screen.width, at.y * screen.height);
        }
    }
}
