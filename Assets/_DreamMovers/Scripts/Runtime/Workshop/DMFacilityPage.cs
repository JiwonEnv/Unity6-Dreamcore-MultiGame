using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>A facility and its repair steps; the next one can be paid for.</summary>
    public class DMFacilityPage : IDMStationPage
    {
        readonly DMWorkshop workshop;
        readonly DMFacilityData facility;

        public DMFacilityPage(DMWorkshop workshop, DMFacilityData facility)
        {
            this.workshop = workshop;
            this.facility = facility;
        }

        public string Title => facility.displayName;
        public string Body => facility.description;

        public void GetCards(List<DMStationCard> cards)
        {
            int level = workshop.LevelOf(facility);
            for (int i = 0; i < facility.levels.Count; i++)
            {
                DMFacilityLevel step = facility.levels[i];
                bool next = i == level;
                bool billOpen = workshop.Status.Bill > 0;
                bool canPay = !billOpen && workshop.Money >= step.cost;
                string note = i < level ? "다 고쳤다"
                    : !next ? "앞 단계를 먼저 고쳐야 한다"
                    : billOpen ? "!먼저 장부의 돈을 내야 한다"
                    : (canPay ? "" : "!") + $"수리비 {workshop.Rules.Money(step.cost)}";
                string risk = next && canPay ? DMRunForecast.PurchaseNote(workshop, step.cost) : null;
                cards.Add(new DMStationCard
                {
                    Title = $"{i + 1}단계",
                    Detail = step.unlocks,
                    Notes = risk != null ? new[] { note, risk } : new[] { note },
                    Button = next ? "고치기" : null,
                    Enabled = next && canPay
                });
            }
        }

        public void Press(int card)
        {
            if (card == workshop.LevelOf(facility))
            {
                workshop.RepairRpc((byte)workshop.Rules.facilities.IndexOf(facility), (byte)card);
            }
        }
    }
}
