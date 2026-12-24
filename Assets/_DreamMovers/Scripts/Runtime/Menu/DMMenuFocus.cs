using System.Collections.Generic;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Choosing in the menus with the arrow keys or a gamepad. UI Toolkit already moves the focus and presses what has it;
    /// this gives it somewhere to start and keeps it on the screen that is on top. With the mouse nothing is focused.
    /// </summary>
    public class DMMenuFocus
    {
        readonly List<VisualElement> layers = new List<VisualElement>();

        /// <summary>A screen or pop-up that lies over or under others.</summary>
        public void Add(VisualElement layer)
        {
            if (layer != null)
            {
                layers.Add(layer);
            }
        }

        /// <summary>Every frame: the layer on top (null when there is none), and what to start from in it.</summary>
        public void Tick(VisualElement top, VisualElement first)
        {
            if (top?.panel == null)
            {
                return;
            }
            var focused = top.focusController.focusedElement as VisualElement;
            if (focused != null && !top.Contains(focused) && layers.Exists(layer => layer.Contains(focused)))
            {
                // On a button behind the pop-up.
                focused.Blur();
                focused = null;
            }
            if (focused == null && DMMenuKeys.Moved)
            {
                (first ?? FirstButton(top))?.Focus();
            }
        }

        static VisualElement FirstButton(VisualElement top) =>
            top.Query<Button>().Where(button => button.canGrabFocus && button.resolvedStyle.visibility == Visibility.Visible
                && button.worldBound.width > 0f).First();
    }
}
