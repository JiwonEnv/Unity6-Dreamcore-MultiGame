using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// What the monsters of this dream know now, on the pause screen: the message says it only once, and whoever hid or ran
    /// missed it. A line per trick, in the words of the message (<see cref="DMLesson"/>). Hidden while they know nothing.
    /// </summary>
    public class DMLearnedList
    {
        readonly VisualElement panel;
        readonly VisualElement lines;
        readonly Label note;
        ulong shown;

        public DMLearnedList(VisualElement root)
        {
            panel = root.Q("learned");
            lines = root.Q("learned-lines");
            note = root.Q<Label>("learned-note");
        }

        public void Refresh()
        {
            shown = DMLearning.State;
            lines.Clear();
            if (shown != 0)
            {
                DMLearningSettings settings = DMLearning.Instance.Settings;
                foreach (DMLesson lesson in settings.lessons)
                {
                    int level = DMLearning.Level(lesson.trick);
                    if (level > 0 && level <= lesson.steps.Count)
                    {
                        var line = new Label(LineOf(lesson, level));
                        line.AddToClassList("learned-line");
                        lines.Add(line);
                    }
                }
                note.text = DMText.Of("다른 방법을 쓰면 조금씩 잊는다");
                DMScreenKit.SetVisible(note, settings.forgetSeconds > 0f);
            }
            DMScreenKit.SetVisible(panel, lines.childCount > 0);
        }

        /// <summary>Every frame while the screen is up.</summary>
        public void Tick()
        {
            if (shown != DMLearning.State)
            {
                Refresh();
            }
        }

        /// <summary>The message's first line says that something was learned, the rest what.</summary>
        static string LineOf(DMLesson lesson, int level)
        {
            string words = DMText.Of(lesson.steps[level - 1].words);
            int rest = words.IndexOf('\n');
            string what = rest >= 0 ? words.Substring(rest + 1) : words;
            return string.IsNullOrEmpty(lesson.who) ? what : $"{DMText.Of(lesson.who)}: {what}";
        }
    }
}
