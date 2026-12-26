using System.Collections.Generic;
using System.Linq;

namespace DreamMovers
{
    /// <summary>The quest board: what hangs there, what each asks for, and (host) how hard the dream is and leaving for one.</summary>
    public class DMQuestBoardPage : IDMStationPage
    {
        readonly DMWorkshop workshop;

        public DMQuestBoardPage(DMWorkshop workshop) => this.workshop = workshop;

        public string Title => DMText.Of("의뢰 게시판");

        public string Body
        {
            get
            {
                if (workshop.Status.Bill > 0)
                {
                    return DMText.With($"먼저 장부에서 {workshop.Rules.Money(workshop.Status.Bill)}을(를) 내야 출발할 수 있다.");
                }
                string leaving = workshop.IsServer ? DMText.Of("하나를 고르면 모두 함께 꿈으로 출발한다.") : DMText.Of("방장이 고르면 모두 함께 꿈으로 출발한다.");
                return Strength != null ? $"{leaving} {DMText.Of(Strength.effect)}" : leaving;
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
                DMDreamWeather weather = DMWeather.Of(quest, workshop.Offers[i].Seed);
                int reward = quest.RewardIn(weather, workshop.Strength);
                if (weather != null)
                {
                    notes.Add(weather.extraReward > 0 ? DMText.With($"{weather.Line} (보수 +{weather.extraReward}%)") : weather.Line);
                }
                DMFavor favor = DMFavors.Of(quest, workshop.Offers[i].Seed);
                if (favor != null)
                {
                    notes.Add(DMText.With($"특별 부탁 +{favor.extraReward}%: {favor.Title}"));
                }
                notes.Add(DMText.With($"보수 {workshop.Rules.Money(reward)} · 평판 +{quest.reputationOnSuccess}"));
                if (workshop.Status.Bill == 0)
                {
                    notes.Add(DMRunForecast.QuestNote(workshop, reward));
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
                    Title = $"{DMText.Of(quest.displayName)}  {new string('★', quest.difficulty)}",
                    Detail = DMText.Of(quest.description),
                    Notes = notes.ToArray(),
                    Button = workshop.IsServer ? DMText.Of("이 의뢰로 출발") : null,
                    Enabled = workshop.Status.Bill == 0 && quest.IsOpenTo(workshop)
                });
            }
        }

        DMDreamStrength Strength => workshop.HasStrengthChoice ? workshop.Strength : null;

        /// <summary>How hard the monsters are, for whichever quest is taken.</summary>
        public string Option => Strength is DMDreamStrength strength
            ? DMText.With($"꿈의 세기: {DMText.Of(strength.displayName)} ({PayOf(strength)})") : null;

        public bool CanPressOption => workshop.IsServer;

        public void PressOption() => workshop.NextStrength();

        static string PayOf(DMDreamStrength strength) => strength.extraReward == 0 ? DMText.Of("보수 그대로") : DMText.With($"보수 {strength.extraReward:+0;-0}%");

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
