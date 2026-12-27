using System.Collections.Generic;
using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>The quest board: what hangs there, what each asks for, and (host) how hard the dream is and leaving for one.</summary>
    public class DMQuestBoardPage : IDMStationPage
    {
        readonly DMWorkshop workshop;
        /// <summary>The offers behind the cards on screen: one whose quest is unknown (another version of the game) gets no card.</summary>
        readonly List<int> shown = new List<int>();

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
                if (Strength != null)
                {
                    leaving = $"{leaving} {DMText.Of(Strength.effect)}";
                }
                return $"{leaving}\n{DMRunForecast.FailureNote(workshop.Rules)}.";
            }
        }

        public void GetCards(List<DMStationCard> cards)
        {
            shown.Clear();
            for (int i = 0; i < workshop.Offers.Count; i++)
            {
                DMQuestData quest = workshop.QuestOf(workshop.Offers[i]);
                if (quest == null)
                {
                    continue;
                }
                shown.Add(i);
                var notes = new List<string>();
                bool open = quest.IsOpenTo(workshop);
                bool wished = Wishes != null && Wishes.Has(Me, workshop.Offers[i]);
                List<string> wishing = Wishes != null ? Wishes.NamesFor(workshop.Offers[i]) : null;
                if (wishing != null && wishing.Count > 0)
                {
                    notes.Add(DMText.With($"가고 싶은 사람: {string.Join(", ", wishing)}"));
                }
                var lines = new List<DMStationLine>();
                AddTasks(lines, quest.DrawTasks(workshop.Offers[i].Seed));
                DMDreamWeather weather = DMWeather.Of(quest, workshop.Offers[i].Seed);
                int reward = quest.RewardIn(weather, workshop.Strength);
                if (weather != null)
                {
                    lines.Add(new DMStationLine(weather.Line, Extra(weather.extraReward), true));
                }
                DMFavor favor = DMFavors.Of(quest, workshop.Offers[i].Seed);
                if (favor != null)
                {
                    lines.Add(new DMStationLine(DMText.With($"특별 부탁: {favor.Title}"), Extra(favor.extraReward), true));
                }
                string risk = workshop.Status.Bill == 0 ? DMRunForecast.QuestNote(workshop, reward) : null;
                if (risk != null)
                {
                    notes.Add(risk);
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
                    Lines = lines.ToArray(),
                    Notes = notes.ToArray(),
                    Pay = workshop.Rules.Money(reward),
                    PaySide = DMText.With($"평판 +{quest.reputationOnSuccess}"),
                    Button = !workshop.IsServer ? null : IsLeavingFor(i) ? DMText.Of("출발 취소") : DMText.Of("출발"),
                    Enabled = workshop.Status.Bill == 0 && open,
                    Second = Wishes == null ? null : wished ? DMText.Of("고른 것 취소") : DMText.Of("가고 싶어요"),
                    SecondEnabled = open || wished
                });
            }
        }

        /// <summary>Null when there is nobody to tell.</summary>
        static DMQuestWishes Wishes => DMQuestWishes.Instance != null && DMQuestWishes.Instance.IsUseful ? DMQuestWishes.Instance : null;

        bool IsLeavingFor(int offer) => DMDeparture.Instance != null && offer < workshop.Offers.Count && DMDeparture.Instance.IsLeavingFor(workshop.Offers[offer]);

        static ulong Me => NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId : 0;

        DMDreamStrength Strength => workshop.HasStrengthChoice ? workshop.Strength : null;

        /// <summary>How hard the monsters are, for whichever quest is taken.</summary>
        public string Option => Strength is DMDreamStrength strength
            ? DMText.With($"꿈의 세기: {DMText.Of(strength.displayName)} ({PayOf(strength)})") : null;

        public bool CanPressOption => workshop.IsServer;

        public void PressOption() => workshop.NextStrength();

        static string PayOf(DMDreamStrength strength) => strength.extraReward == 0 ? DMText.Of("보수 그대로") : DMText.With($"보수 {strength.extraReward:+0;-0}%");

        /// <summary>What it adds to the pay, or nothing.</summary>
        static string Extra(int percent) => percent > 0 ? $"+{percent}%" : string.Empty;

        /// <summary>What has to be done there, in the words of the list inside the dream, for as many players as there are now.</summary>
        void AddTasks(List<DMStationLine> lines, List<DMDreamTask> tasks)
        {
            foreach (DMDreamTask task in tasks)
            {
                lines.Add(new DMStationLine(task.Title, task.AmountText(workshop.PlayerCount)));
            }
        }

        public void Press(int card)
        {
            if (card >= shown.Count)
            {
                return;
            }
            if (DMDeparture.Instance == null)
            {
                workshop.Depart(shown[card]);
            }
            else if (IsLeavingFor(shown[card]))
            {
                DMDeparture.Instance.Cancel();
            }
            else
            {
                DMDeparture.Instance.Begin(shown[card]);
            }
        }

        public void PressSecond(int card)
        {
            if (Wishes != null && card < shown.Count && shown[card] < workshop.Offers.Count)
            {
                Wishes.ToggleRpc(workshop.Offers[shown[card]]);
            }
        }

        public void Follow(System.Action changed)
        {
            if (DMQuestWishes.Instance != null)
            {
                DMQuestWishes.Instance.Changed += changed;
            }
            if (DMDeparture.Instance != null)
            {
                DMDeparture.Instance.Changed += changed;
            }
        }

        public void StopFollowing(System.Action changed)
        {
            if (DMQuestWishes.Instance != null)
            {
                DMQuestWishes.Instance.Changed -= changed;
            }
            if (DMDeparture.Instance != null)
            {
                DMDeparture.Instance.Changed -= changed;
            }
        }
    }
}
