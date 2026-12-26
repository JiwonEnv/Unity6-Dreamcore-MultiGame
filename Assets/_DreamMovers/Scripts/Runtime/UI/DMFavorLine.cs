using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>The special request under the tasks on the HUD, and how it stands (styles in UI_Hud.uss, "favor").</summary>
    public class DMFavorLine
    {
        readonly Label label;
        (DMFavor Favor, DMFavorState State, int Count) shown;

        public DMFavorLine(Label label)
        {
            this.label = label;
            label.style.display = DisplayStyle.None;
        }

        public void Update()
        {
            DMFavors favors = DMFavors.Instance;
            var now = favors != null ? (favors.Current, favors.State, favors.Count) : default;
            if (now == shown)
            {
                return;
            }
            shown = now;
            label.style.display = now.Item1 != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (now.Item1 == null)
            {
                return;
            }
            label.EnableInClassList("favor--kept", now.Item2 == DMFavorState.Kept);
            label.EnableInClassList("favor--missed", now.Item2 == DMFavorState.Missed);
            string title = now.Item1.Title;
            label.text = now.Item2 == DMFavorState.Kept ? DMText.With($"부탁 지킴: {title}")
                : now.Item2 == DMFavorState.Missed ? DMText.With($"부탁 놓침: {title}")
                : now.Item1.IsGoal ? DMText.With($"부탁: {title} {now.Item3}/{now.Item1.amount}")
                : DMText.With($"부탁: {title}");
        }
    }
}
