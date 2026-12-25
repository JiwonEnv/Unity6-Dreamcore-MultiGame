using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>A number that runs to its new value and pops, so that a change is seen. The first one is just there.</summary>
    public class DMCountUp
    {
        const float Seconds = 0.5f;
        const long StepMs = 30;

        readonly Label label;
        readonly Func<int, string> write;
        int from;
        int to;
        float startedAt;
        bool any;
        int written;
        IVisualElementScheduledItem running;

        /// <param name="write">The number as it is shown ("1,200냥").</param>
        public DMCountUp(Label label, Func<int, string> write)
        {
            this.label = label;
            this.write = write;
        }

        public int Target => to;

        public void Set(int value)
        {
            if (any && value == to)
            {
                return;
            }
            if (!any || DMSettings.Current.reduceMotion)
            {
                any = true;
                Jump(value);
                return;
            }
            from = Shown;
            to = value;
            startedAt = Time.unscaledTime;
            running?.Pause();
            running = label.schedule.Execute(Step).Every(StepMs).Until(() => written == to);
            DMMotion.Pop(label);
        }

        /// <summary>At once, whatever it was doing (the place it is shown in has just opened).</summary>
        public void Jump(int value)
        {
            any = true;
            running?.Pause();
            from = to = value;
            Write(value);
        }

        int Shown
        {
            get
            {
                float part = Mathf.Clamp01((Time.unscaledTime - startedAt) / Seconds);
                // Quick at first, then settling.
                return part >= 1f ? to : from + Mathf.RoundToInt((to - from) * (1f - Mathf.Pow(1f - part, 3f)));
            }
        }

        void Step() => Write(Shown);

        void Write(int value)
        {
            written = value;
            label.text = write(value);
        }
    }
}
