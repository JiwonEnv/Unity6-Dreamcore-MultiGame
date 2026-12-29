using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The settings' rows about the microphone: which one is used, and a test in which the player hears themself while a bar
    /// moves (<see cref="DMMicTest"/>). Numbers: <see cref="DMMicSettings"/>.
    /// </summary>
    public class DMMicRow
    {
        const long TickMs = 16;
        /// <summary>How soon one that was plugged in is in the list.</summary>
        const long LookMs = 1000;

        readonly DropdownField choice;
        readonly Button button;
        readonly VisualElement bar;
        readonly Label none;
        readonly IVisualElementScheduledItem ticking;
        readonly IVisualElementScheduledItem looking;
        /// <summary>In the order of the list; the first is the default, an empty name.</summary>
        readonly List<string> names = new List<string>();
        float shown;

        public DMMicTest Test { get; } = new DMMicTest();

        /// <summary>How far the bar is out, 0..1 (tests).</summary>
        public float Shown => shown;

        /// <param name="changed">Another microphone was chosen.</param>
        public DMMicRow(VisualElement root, Action changed)
        {
            choice = root.Q<DropdownField>("microphone");
            button = root.Q<Button>("mic-test-button");
            bar = root.Q("mic-level");
            none = root.Q<Label>("mic-none");
            choice?.RegisterValueChangedCallback(_ =>
            {
                DMSettings.Current.microphone = names[Mathf.Max(0, choice.index)];
                changed();
            });
            // Steam has its own list, in its own settings.
            DMScreenKit.SetVisible(choice, !DMMicSettings.Current.useSteam);
            DMScreenKit.OnClick(root, "mic-test-button", Toggle);
            ticking = root.schedule.Execute(Tick).Every(TickMs);
            ticking.Pause();
            looking = root.schedule.Execute(Show).Every(LookMs);
            looking.Pause();
        }

        /// <summary>The page is up: keep the list as it is on the computer.</summary>
        public void Watch(bool on)
        {
            if (on)
            {
                Show();
                looking.Resume();
            }
            else
            {
                looking.Pause();
            }
        }

        /// <param name="with">See <see cref="DMMicTest.Start"/>.</param>
        public void Start(IDMVoiceBackend with = null)
        {
            Test.Start(with);
            Show();
        }

        public void Stop()
        {
            if (Test.IsOn)
            {
                Test.Stop();
                Show();
            }
        }

        void Toggle()
        {
            if (Test.IsOn)
            {
                Stop();
            }
            else
            {
                Start();
            }
        }

        /// <summary>The list, the button and the note as they are now; the bar is empty while nothing is tried.</summary>
        public void Show()
        {
            Fill();
            if (button == null || bar == null)
            {
                return;
            }
            bool can = Test.IsOn || DMMicTest.CanStart;
            button.text = Test.IsOn ? DMText.Of("그만 듣기") : DMText.Of("들어 보기");
            button.SetEnabled(can);
            DMScreenKit.SetVisible(none, !can && DMMicrophones.Names.Length == 0);
            if (Test.IsOn)
            {
                ticking.Resume();
            }
            else
            {
                ticking.Pause();
                shown = 0f;
                bar.style.width = Length.Percent(0f);
            }
        }

        void Fill()
        {
            if (choice == null)
            {
                return;
            }
            string usual = DMMicrophones.DefaultName;
            var labels = new List<string> { usual != null ? DMText.With($"기본: {usual}") : DMText.Of("기본") };
            names.Clear();
            names.Add(string.Empty);
            foreach (string name in DMMicrophones.Names)
            {
                names.Add(name);
                labels.Add(name);
            }
            string saved = DMSettings.Current.microphone;
            if (!names.Contains(saved))
            {
                names.Add(saved);
                labels.Add(DMText.With($"{saved} (빠져 있음)"));
            }
            choice.choices = labels;
            choice.SetValueWithoutNotify(labels[names.IndexOf(saved)]);
        }

        void Tick(TimerState passed)
        {
            Test.Tick();
            if (!Test.IsOn)
            {
                Show();
                return;
            }
            DMMicSettings options = DMMicSettings.Current;
            // Up at once, down slowly: a voice flickers.
            shown = Mathf.Max(Mathf.Clamp01(Test.Loudness / options.barFull), shown - options.barFall * passed.deltaTime / 1000f);
            bar.style.width = Length.Percent(Mathf.Max(0f, shown) * 100f);
        }
    }
}
