using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Moves what is on the screen: in, out, and a pop when it changes. How far and how long is only in UI_Motion.uss;
    /// this puts its classes on and off at the right moment.
    /// </summary>
    public static class DMMotion
    {
        const string Moves = "moves";
        const string From = "moves--from";
        const string To = "moves--to";
        const string Pops = "pops";
        const string PopNow = "pops--now";
        const string Swings = "swings";
        const string SwingNow = "swings--now";
        /// <summary>A style has to be on for a frame before leaving it can be seen.</summary>
        const long NextFrameMs = 16;

        /// <summary>Is it up, not counting one that is on its way out.</summary>
        public static bool IsShown(VisualElement element) => element.style.display != DisplayStyle.None && !element.ClassListContains(To);

        /// <summary>Brings it in or sends it away. May be asked every frame: only a change does something.</summary>
        public static void Show(VisualElement element, bool visible)
        {
            if (element == null || IsShown(element) == visible)
            {
                return;
            }
            if (visible)
            {
                Enter(element);
            }
            else
            {
                Leave(element);
            }
        }

        /// <param name="delayMs">For lines that come one after another.</param>
        public static void Enter(VisualElement element, long delayMs = 0)
        {
            element.style.display = DisplayStyle.Flex;
            element.AddToClassList(Moves);
            element.RemoveFromClassList(To);
            element.AddToClassList(From);
            element.schedule.Execute(() => element.RemoveFromClassList(From)).StartingIn(NextFrameMs + delayMs);
        }

        static void Leave(VisualElement element)
        {
            element.AddToClassList(Moves);
            element.RemoveFromClassList(From);
            element.AddToClassList(To);
            // Nothing on it can be pressed any more.
            element.RegisterCallback<PointerDownEvent>(Swallow, TrickleDown.TrickleDown);
            element.RegisterCallback<PointerUpEvent>(Swallow, TrickleDown.TrickleDown);
            element.RegisterCallback<NavigationSubmitEvent>(Swallow, TrickleDown.TrickleDown);
            // The style with its time is there a frame later.
            element.schedule.Execute(() => element.schedule.Execute(() => Gone(element)).StartingIn(LongestMs(element))).StartingIn(NextFrameMs);
        }

        /// <summary>Without the way out: another screen takes its place.</summary>
        public static void Hide(VisualElement element)
        {
            element.style.display = DisplayStyle.None;
            element.RemoveFromClassList(From);
            element.RemoveFromClassList(To);
        }

        static void Gone(VisualElement element)
        {
            // It may have been asked back meanwhile.
            if (element.ClassListContains(To))
            {
                Hide(element);
            }
        }

        static void Swallow(EventBase pressed)
        {
            if (((VisualElement)pressed.currentTarget).ClassListContains(To))
            {
                pressed.StopImmediatePropagation();
            }
        }

        static long LongestMs(VisualElement element)
        {
            IEnumerable<TimeValue> times = element.resolvedStyle.transitionDuration;
            return (long)times.Select(t => t.unit == TimeUnit.Second ? t.value * 1000f : t.value).DefaultIfEmpty(0f).Max();
        }

        /// <summary>It just changed: larger for a moment.</summary>
        public static void Pop(VisualElement element)
        {
            element.AddToClassList(Pops);
            element.AddToClassList(PopNow);
            element.schedule.Execute(() => element.RemoveFromClassList(PopNow)).StartingIn(NextFrameMs);
        }

        /// <summary>Something that hangs or is stuck in was moved: a little to the side, and back in ever smaller swings. How far: its style with "swings--now".</summary>
        public static void Swing(VisualElement element)
        {
            element.AddToClassList(Swings);
            element.AddToClassList(SwingNow);
            // The style with its time is there a frame later.
            element.schedule.Execute(() => element.schedule.Execute(() => element.RemoveFromClassList(SwingNow)).StartingIn(LongestMs(element))).StartingIn(NextFrameMs);
        }
    }
}
