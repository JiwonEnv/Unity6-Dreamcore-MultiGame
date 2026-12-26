using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// A mark on a place in the world, seen through walls: a small diamond on the spot and over it two lines of words. A spot
    /// that is out of sight keeps its mark at the edge of the screen, on the side to turn to. Styles: UI_Friends.uss, "point".
    /// </summary>
    public class DMSpotMark : VisualElement
    {
        /// <summary>The middle part of the screen it stays in; along the edges the tasks, the pocket and the news have their places.</summary>
        static readonly Rect Part = Rect.MinMaxRect(0.1f, 0.2f, 0.9f, 0.78f);

        /// <summary>How far down the marks at the sides stand: on the left under the tasks, on the right over the card of what is in the hand.</summary>
        const float LeftSide = 0.5f;
        const float RightSide = 0.28f;

        readonly Label title = new Label();
        readonly Label from = new Label();
        string shownNote;
        int shownMeters = -1;

        public DMSpotMark()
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

        public string Title => title.text;

        /// <param name="note">In front of how far it is; may be empty.</param>
        public void Show(string name, string note, Vector3 position, Camera view)
        {
            style.display = DisplayStyle.Flex;
            if (title.text != name)
            {
                title.text = name;
            }
            int meters = Mathf.RoundToInt(Vector3.Distance(view.transform.position, position));
            if (meters != shownMeters || note != shownNote)
            {
                shownMeters = meters;
                shownNote = note;
                from.text = note.Length > 0 ? DMText.With($"{note}  ·  {meters}m") : DMText.With($"{meters}m");
            }
            Vector2 at = Place(position, view, out bool outside);
            EnableInClassList("point--outside", outside);
            style.translate = new Translate(at.x, at.y);
        }

        public void Hide() => style.display = DisplayStyle.None;

        Vector2 Place(Vector3 position, Camera view, out bool outside)
        {
            Vector3 seen = view.WorldToViewportPoint(position);
            var at = new Vector2(seen.x, 1f - seen.y);
            bool behind = seen.z < 0.05f;
            outside = behind || !Part.Contains(at);
            if (behind || at.x < Part.xMin || at.x > Part.xMax)
            {
                // Behind, everything is mirrored: to the side it is on, never in the middle.
                bool left = behind ? view.transform.InverseTransformPoint(position).x < 0f : at.x < Part.xMin;
                at = left ? new Vector2(Part.xMin, LeftSide) : new Vector2(Part.xMax, RightSide);
            }
            at = Vector2.Min(Vector2.Max(at, Part.min), Part.max);
            Rect screen = panel.visualTree.layout;
            return new Vector2(at.x * screen.width, at.y * screen.height);
        }
    }
}
