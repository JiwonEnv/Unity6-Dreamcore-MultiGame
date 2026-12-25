using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Choosing in the menus with the arrow keys or a gamepad. UI Toolkit presses what has the focus and turns bars left and
    /// right; up and down are done here, because it only goes to what lies straight above or below and else starts over at
    /// the other end. Also gives the first press somewhere to start and keeps the focus on the screen on top.
    /// With the mouse nothing is focused.
    /// </summary>
    public class DMMenuFocus
    {
        readonly List<VisualElement> layers = new List<VisualElement>();
        VisualElement panelRoot;
        VisualElement top;
        VisualElement first;

        /// <summary>The panel outlives the scene, so <see cref="StopListening"/> goes with it.</summary>
        public void Listen(VisualElement root)
        {
            StopListening();
            panelRoot = root.panel?.visualTree;
            panelRoot?.RegisterCallback<NavigationMoveEvent>(OnMove, TrickleDown.TrickleDown);
        }

        public void StopListening()
        {
            panelRoot?.UnregisterCallback<NavigationMoveEvent>(OnMove, TrickleDown.TrickleDown);
            panelRoot = null;
        }

        /// <summary>A screen or pop-up that lies over or under others.</summary>
        public void Add(VisualElement layer)
        {
            if (layer != null)
            {
                layers.Add(layer);
            }
        }

        /// <summary>Every frame: the layer on top (null when there is none, or it has keys of its own), and what to start from in it.</summary>
        public void SetTop(VisualElement topLayer, VisualElement startFrom)
        {
            top = topLayer?.panel != null ? topLayer : null;
            first = startFrom;
            if (top?.focusController.focusedElement is VisualElement focused && !top.Contains(focused) && layers.Exists(layer => layer.Contains(focused)))
            {
                // On a button behind the pop-up.
                focused.Blur();
            }
        }

        void OnMove(NavigationMoveEvent move)
        {
            if (top == null)
            {
                return;
            }
            var focused = top.focusController.focusedElement as VisualElement;
            VisualElement next;
            if (focused == null)
            {
                next = first ?? top.Query<Button>().Where(CanBeChosen).First();
            }
            else if (top.Contains(focused) && (move.direction == NavigationMoveEvent.Direction.Up || move.direction == NavigationMoveEvent.Direction.Down))
            {
                next = Nearest(top, focused, move.direction == NavigationMoveEvent.Direction.Up);
            }
            else
            {
                // Left and right, or an open drop-down list, which lies outside every layer.
                return;
            }
            move.StopPropagation();
            top.focusController.IgnoreEvent(move);
            if (next != null)
            {
                next.Focus();
                DMSounds.Play(DMSoundCue.Hover);
                next.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(next);
            }
        }

        /// <summary>The next one up or down; what is less far to the side when two are as near. Null at the end.</summary>
        static VisualElement Nearest(VisualElement top, VisualElement from, bool up)
        {
            const float sideways = 0.1f;
            Rect here = from.worldBound;
            VisualElement best = null;
            float least = float.MaxValue;
            top.Query<VisualElement>().Where(CanBeChosen).ForEach(element =>
            {
                Rect there = element.worldBound;
                float away = up ? here.yMin - there.yMax : there.yMin - here.yMax;
                float score = away + sideways * Mathf.Abs(there.center.x - here.center.x);
                if (away >= 0f && score < least)
                {
                    least = score;
                    best = element;
                }
            });
            return best;
        }

        /// <summary>A button, or the part of a setting that takes the focus, and it can be seen.</summary>
        static bool CanBeChosen(VisualElement element)
        {
            if (!element.canGrabFocus || element.delegatesFocus || element.tabIndex < 0 || !(element.worldBound.width > 0f)
                || element is ScrollView || element.ClassListContains(ScrollView.contentUssClassName) || element.GetFirstAncestorOfType<Scroller>() != null)
            {
                return false;
            }
            for (VisualElement e = element; e != null; e = e.hierarchy.parent)
            {
                if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.visibility == Visibility.Hidden)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
