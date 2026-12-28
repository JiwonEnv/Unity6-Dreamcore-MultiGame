using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Choosing in the menus with the arrow keys or a gamepad. UI Toolkit presses what has the focus and turns bars left and
    /// right; going from one to the next is done here, because it only goes to what lies straight in line and else starts
    /// over at the other end. Also gives the first press somewhere to start, keeps the focus on the screen on top, and finds
    /// its place again when a screen fills its list anew. With the mouse nothing is focused.
    /// </summary>
    public class DMMenuFocus
    {
        /// <summary>After the first touch of the pad, before something is chosen by itself: that touch may have meant to choose.</summary>
        const float SettleSeconds = 0.3f;
        const float ScrollPerSecond = 1100f;
        /// <summary>Neighbours may touch, and a rounding may lay them over each other a little (px).</summary>
        const float Overlap = 1f;

        readonly List<VisualElement> layers = new List<VisualElement>();
        VisualElement panelRoot;
        VisualElement top;
        VisualElement first;
        /// <summary>Where the last chosen one was; it may be gone since.</summary>
        Rect? place;

        /// <summary>A drop-down list is open: Esc and B close that, not the screen.</summary>
        public bool IsListOpen { get; private set; }

        public bool IsNothingFocused => panelRoot?.focusController != null && panelRoot.focusController.focusedElement == null;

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
            VisualElement next = topLayer?.panel != null ? topLayer : null;
            if (next != top)
            {
                place = null;
                top = next;
                if (top != null && !layers.Contains(top))
                {
                    layers.Add(top);
                }
            }
            first = startFrom;
            IsListOpen = top != null && top.panel.visualTree.Q(className: "unity-base-dropdown") != null;
            if (top == null || IsListOpen)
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
            if (focused != null)
            {
                place = focused.worldBound;
                Scroll(focused);
            }
            else if (DMLastInput.IsPad && Time.unscaledTime - DMLastInput.Since > SettleSeconds)
            {
                // Someone with a gamepad sees at once what A would press.
                (place.HasValue ? At(place.Value) : Start())?.Focus();
            }
        }

        /// <summary>Playing goes on: a button that just disappeared must not be pressed by the next A or Enter.</summary>
        public void LetGo()
        {
            place = null;
            if (panelRoot?.focusController?.focusedElement is VisualElement focused && layers.Exists(layer => layer.Contains(focused)))
            {
                focused.Blur();
            }
        }

        /// <summary>What the screen says, else the line its label is on already, else the first in its list ("dm-pad-first"), else the first button.</summary>
        VisualElement Start() => first ?? top.Q<DMMenuTag>()?.Chosen ?? top.Q(className: "dm-pad-first")?.Query<Button>().Where(CanBeChosen).First() ?? top.Query<Button>().Where(CanBeChosen).First();

        /// <summary>What lies nearest to where the last chosen one was. Null while the new list has no places yet.</summary>
        VisualElement At(Rect where)
        {
            VisualElement best = null;
            float least = float.MaxValue;
            top.Query<VisualElement>().Where(CanBeChosen).ForEach(element =>
            {
                float away = (element.worldBound.center - where.center).sqrMagnitude;
                if (away < least)
                {
                    least = away;
                    best = element;
                }
            });
            return best;
        }

        /// <summary>The right stick moves the long text of a screen ("dm-pad-scroll"), or else the list the focus is in.</summary>
        void Scroll(VisualElement focused)
        {
            float push = DMMenuKeys.Scroll;
            if (push == 0f)
            {
                return;
            }
            ScrollView view = top.Query<ScrollView>(className: "dm-pad-scroll").Where(v => v.worldBound.height > 0f).First() ?? focused.GetFirstAncestorOfType<ScrollView>();
            if (view != null)
            {
                view.verticalScroller.value -= push * ScrollPerSecond * Time.unscaledDeltaTime;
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
            bool upDown = move.direction == NavigationMoveEvent.Direction.Up || move.direction == NavigationMoveEvent.Direction.Down;
            bool sideways = move.direction == NavigationMoveEvent.Direction.Left || move.direction == NavigationMoveEvent.Direction.Right;
            if (focused == null && top.Q<DMMenuTag>()?.Chosen is Button marked)
            {
                // Nothing has the focus, but a line is marked already: on from there.
                next = Nearest(top, marked, move.direction) ?? marked;
            }
            else if (focused == null)
            {
                next = place.HasValue ? At(place.Value) : Start();
            }
            else if (top.Contains(focused) && (upDown || (sideways && focused is Button)))
            {
                next = Nearest(top, focused, move.direction);
            }
            else
            {
                // A bar or a switch turned left and right, or an open drop-down list, which lies outside every layer.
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

        /// <summary>The next one that way; what is less far to the side when two are as near. Null at the end.</summary>
        static VisualElement Nearest(VisualElement top, VisualElement from, NavigationMoveEvent.Direction way)
        {
            const float aside = 0.1f;
            Rect here = from.worldBound;
            VisualElement best = null;
            float least = float.MaxValue;
            top.Query<VisualElement>().Where(CanBeChosen).ForEach(element =>
            {
                Rect there = element.worldBound;
                float score;
                float away;
                if (way == NavigationMoveEvent.Direction.Up || way == NavigationMoveEvent.Direction.Down)
                {
                    away = way == NavigationMoveEvent.Direction.Up ? here.yMin - there.yMax : there.yMin - here.yMax;
                    score = away + aside * Mathf.Abs(there.center.x - here.center.x);
                }
                else
                {
                    away = way == NavigationMoveEvent.Direction.Left ? here.xMin - there.xMax : there.xMin - here.xMax;
                    score = away + Mathf.Abs(there.center.y - here.center.y);
                    if (there.yMax <= here.yMin || there.yMin >= here.yMax)
                    {
                        // Only along the same row: another row is for up and down.
                        return;
                    }
                }
                if (away >= -Overlap && score < least && element != from)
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
