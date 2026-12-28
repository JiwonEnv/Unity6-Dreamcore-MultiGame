using System.Collections.Generic;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>The part of the loading screen that tells which quest they are off to and what has to be done there. Everyone knows it from <see cref="DMWorkshop.GoingTo"/>.</summary>
    public class DMLoadingQuest
    {
        readonly VisualElement box;
        readonly Label name;
        readonly VisualElement tasks;
        readonly Label more;
        DMQuestOffer shown;
        bool any;

        public DMLoadingQuest(VisualElement root)
        {
            box = root?.Q("loading-quest");
            name = root?.Q<Label>("loading-quest-name");
            tasks = root?.Q("loading-quest-tasks");
            more = root?.Q<Label>("loading-quest-more");
        }

        /// <param name="toDream">On the way into a dream, or building it.</param>
        public void Show(bool toDream)
        {
            DMWorkshop workshop = DMWorkshop.Instance;
            DMQuestData quest = toDream && workshop != null ? workshop.QuestOf(workshop.GoingTo) : null;
            DMScreenKit.SetVisible(box, quest != null);
            if (quest == null || (any && shown.Equals(workshop.GoingTo)))
            {
                return;
            }
            any = true;
            shown = workshop.GoingTo;
            Fill(quest, shown.Seed, workshop.PlayerCount);
        }

        void Fill(DMQuestData quest, int seed, int players)
        {
            name.text = quest.Headline;
            tasks.Clear();
            foreach (DMDreamTask task in quest.DrawTasks(seed))
            {
                var row = new VisualElement();
                row.AddToClassList("loading-task");
                row.Add(new DMTaskIcon(task.Objective.Kind));
                row.Add(Text(task.Title, "loading-task-name"));
                row.Add(Text(task.AmountText(players), "loading-task-count"));
                tasks.Add(row);
            }
            var extras = new List<string>();
            DMDreamWeather weather = DMWeather.Of(quest, seed);
            if (weather != null)
            {
                extras.Add(weather.Line);
            }
            DMFavor favor = DMFavors.Of(quest, seed);
            if (favor != null)
            {
                extras.Add(DMText.With($"특별 부탁: {favor.Title}"));
            }
            more.text = string.Join("\n", extras);
            DMScreenKit.SetVisible(more, extras.Count > 0);
        }

        static Label Text(string text, string style)
        {
            var label = new Label(text);
            label.AddToClassList(style);
            return label;
        }
    }
}
