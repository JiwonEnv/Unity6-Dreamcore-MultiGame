using System.Collections.Generic;
using System.Linq;

namespace DreamMovers
{
    /// <summary>The quest board: what hangs there, what each asks for, and (host) leaving for one.</summary>
    public class DMQuestBoardPage : IDMStationPage
    {
        readonly DMWorkshop workshop;

        public DMQuestBoardPage(DMWorkshop workshop) => this.workshop = workshop;

        public string Title => "의뢰 게시판";

        public string Body
        {
            get
            {
                if (workshop.Status.Bill > 0)
                {
                    return $"먼저 장부에서 {workshop.Rules.Money(workshop.Status.Bill)}을(를) 내야 출발할 수 있다.";
                }
                return workshop.IsServer ? "하나를 고르면 모두 함께 꿈으로 출발한다." : "방장이 고르면 모두 함께 꿈으로 출발한다.";
            }
        }

        public void GetCards(List<DMStationCard> cards)
        {
            for (int i = 0; i < workshop.Offers.Count; i++)
            {
                DMQuestData quest = workshop.QuestOf(workshop.Offers[i]);
                if (quest == null)
                {
                    continue;
                }
                var notes = new List<string>();
                AddTasks(notes, quest.DrawTasks(workshop.Offers[i].Seed));
                notes.Add($"보수 {workshop.Rules.Money(quest.reward)} · 평판 +{quest.reputationOnSuccess}");
                if (DMGameState.Instance != null && DMGameState.Instance.LimitsTime)
                {
                    notes.Add($"꿈이 깨기까지 {quest.roundSeconds / 60f:0.#}분 (납품하면 줄어든다)");
                }
                if (workshop.Status.Bill == 0)
                {
                    notes.Add(DMRunForecast.QuestNote(workshop, quest.reward));
                }
                foreach (DMQuestCondition condition in quest.conditions)
                {
                    if (condition != null)
                    {
                        notes.Add((condition.IsMet(workshop) ? "" : "!") + condition.Describe(workshop));
                    }
                }
                cards.Add(new DMStationCard
                {
                    Title = $"{quest.displayName}  {new string('★', quest.difficulty)}",
                    Detail = quest.description,
                    Notes = notes.ToArray(),
                    Button = workshop.IsServer ? "이 의뢰로 출발" : null,
                    Enabled = workshop.Status.Bill == 0 && quest.IsOpenTo(workshop)
                });
            }
        }

        /// <summary>What has to be done there, one line per kind, for as many as there are now.</summary>
        void AddTasks(List<string> notes, List<DMDreamTask> tasks)
        {
            foreach (IGrouping<DMObjective, DMDreamTask> kind in tasks.GroupBy(task => task.Objective))
            {
                notes.Add(kind.Key.Describe(kind, workshop.PlayerCount));
            }
        }

        public void Press(int card)
        {
            // Offers whose quest is unknown get no card (another version of the game), so count past them.
            for (int i = 0, shown = 0; i < workshop.Offers.Count; i++)
            {
                if (workshop.QuestOf(workshop.Offers[i]) != null && shown++ == card)
                {
                    workshop.Depart(i);
                    return;
                }
            }
        }
    }
}
