using System.Collections.Generic;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The settings' right side: what the row under the mouse (or with the keyboard) is for. The words are each row's
    /// tooltip in UI_Settings.uxml. Something to look at under them is an element in the same place, named after the row with
    /// "-try" behind it, and only shows with that row.
    /// </summary>
    public class DMOptionNote
    {
        const string Picture = "-try";

        readonly VisualElement pane;
        readonly Label title;
        readonly Label text;
        readonly List<VisualElement> pictures;

        /// <summary>The row it tells about now.</summary>
        public VisualElement About { get; private set; }
        /// <summary>It turned to another row.</summary>
        public event System.Action Turned;

        public DMOptionNote(VisualElement root)
        {
            pane = root.Q("about");
            title = root.Q<Label>("about-title");
            text = root.Q<Label>("about-text");
            pictures = pane?.Query<VisualElement>().Where(element => element.name != null && element.name.EndsWith(Picture, System.StringComparison.Ordinal)).ToList() ?? new List<VisualElement>();
            root.Query(className: "field").ForEach(row =>
            {
                row.RegisterCallback<PointerEnterEvent>(_ => Show(row));
                row.RegisterCallback<FocusInEvent>(_ =>
                {
                    Show(row);
                    row.AddToClassList("field--chosen");
                });
                row.RegisterCallback<FocusOutEvent>(_ => row.RemoveFromClassList("field--chosen"));
            });
        }

        /// <summary>A page was opened: its first row, until the mouse is on another one.</summary>
        public void ShowFirst(VisualElement page) => Show(page?.Q(className: "field"));

        void Show(VisualElement row)
        {
            bool any = pane != null && row != null && !string.IsNullOrEmpty(row.tooltip);
            DMScreenKit.SetVisible(pane, any);
            if (any)
            {
                title.text = row.Q<Label>(className: "unity-base-field__label")?.text ?? string.Empty;
                text.text = row.tooltip;
                foreach (VisualElement picture in pictures)
                {
                    DMScreenKit.SetVisible(picture, picture.name == row.name + Picture);
                }
            }
            About = row;
            Turned?.Invoke();
        }
    }
}
