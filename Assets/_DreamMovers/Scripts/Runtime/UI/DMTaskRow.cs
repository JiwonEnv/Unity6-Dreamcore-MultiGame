using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>One task on the HUD: the picture of its kind (a check once it is done), its name, how many of how many, and a progress bar (styles in UI_Hud.uss).</summary>
    public class DMTaskRow : VisualElement
    {
        readonly DMTaskIcon icon = new DMTaskIcon();
        readonly Label text = new Label();
        readonly Label count = new Label();
        readonly VisualElement fill = new VisualElement();
        DMObjectiveProgress shown;
        bool any;
        /// <summary>How long the line of a task just done stays lit.</summary>
        const long FreshMs = 500;

        public DMTaskRow()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("task");
            text.AddToClassList("task-text");
            text.pickingMode = PickingMode.Ignore;
            count.AddToClassList("task-count");
            count.pickingMode = PickingMode.Ignore;
            var line = new VisualElement { pickingMode = PickingMode.Ignore };
            line.AddToClassList("task-line");
            line.Add(icon);
            line.Add(text);
            line.Add(count);
            Add(line);
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.AddToClassList("bar");
            fill.AddToClassList("bar-fill");
            fill.pickingMode = PickingMode.Ignore;
            bar.Add(fill);
            Add(bar);
        }

        public void Set(DMObjectiveProgress progress)
        {
            if (any && shown.Equals(progress))
            {
                return;
            }
            if (any && shown.Current != progress.Current)
            {
                DMMotion.Pop(count);
            }
            if (any && !shown.IsComplete && progress.IsComplete)
            {
                AddToClassList("task--fresh");
                schedule.Execute(() => RemoveFromClassList("task--fresh")).StartingIn(FreshMs);
            }
            any = true;
            shown = progress;
            icon.Set(progress.Kind);
            text.text = progress.Title;
            count.text = progress.Count;
            fill.style.width = Length.Percent(progress.Target > 0 ? Mathf.Clamp01((float)progress.Current / progress.Target) * 100f : 0f);
            EnableInClassList("task--done", progress.IsComplete);
        }
    }
}
