using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>One task on the HUD: its line and a stitched progress bar (styles in UI_Hud.uss).</summary>
    public class DMTaskRow : VisualElement
    {
        readonly Label text = new Label();
        readonly VisualElement fill = new VisualElement();
        DMObjectiveProgress shown;
        bool any;

        public DMTaskRow()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("task");
            text.AddToClassList("task-text");
            text.pickingMode = PickingMode.Ignore;
            Add(text);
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
            any = true;
            shown = progress;
            text.text = progress.Label;
            fill.style.width = Length.Percent(progress.Target > 0 ? Mathf.Clamp01((float)progress.Current / progress.Target) * 100f : 0f);
            EnableInClassList("task--done", progress.IsComplete);
        }
    }
}
