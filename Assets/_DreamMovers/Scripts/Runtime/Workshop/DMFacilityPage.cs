using System.Collections.Generic;
using System.Linq;

namespace DreamMovers
{
    /// <summary>A facility and its levels; the next one can be paid for.</summary>
    public class DMFacilityPage : IDMStationPage
    {
        readonly DMWorkshop workshop;
        readonly DMFacilityData facility;

        public DMFacilityPage(DMWorkshop workshop, DMFacilityData facility)
        {
            this.workshop = workshop;
            this.facility = facility;
        }

        public string Title => DMText.Of(facility.displayName);
        public string Body => DMText.Of(facility.description);

        public void GetCards(List<DMStationCard> cards)
        {
            int level = workshop.LevelOf(facility);
            for (int i = 0; i < facility.levels.Count; i++)
            {
                DMFacilityLevel step = facility.levels[i];
                bool next = i == level;
                bool billOpen = workshop.Status.Bill > 0;
                bool canPay = !billOpen && workshop.Money >= step.cost;
                string cost = DMText.With($"드는 돈 {workshop.Rules.Money(step.cost)}");
                string note = i < level ? DMText.Of("갖췄다")
                    : !next ? DMText.Of("앞 단계를 먼저 갖춰야 한다")
                    : billOpen ? "!" + DMText.Of("먼저 장부의 돈을 내야 한다")
                    : (canPay ? "" : "!") + cost;
                List<DMMerchantItem> goods = next && !billOpen ? DMGoodsForWork.Pick(workshop.Rules, workshop.Items, step.cost) : null;
                var notes = new List<string> { note };
                if (i > level || next && billOpen)
                {
                    // It cannot be paid for yet, but it is something to save for.
                    notes.Add(cost);
                }
                string risk = next && canPay ? DMRunForecast.PurchaseNote(workshop, step.cost) : null;
                if (risk != null)
                {
                    notes.Add(risk);
                }
                if (goods != null)
                {
                    notes.Add(DMText.With($"창고에서 쓰는 것: {NamesOf(goods)}"));
                }
                cards.Add(new DMStationCard
                {
                    Title = DMText.With($"{i + 1}단계"),
                    Detail = DMText.Of(step.unlocks),
                    Notes = notes.ToArray(),
                    Button = !next ? null : goods != null ? DMText.Of("돈으로") : DMText.Of("갖추기"),
                    Enabled = next && canPay,
                    Second = goods != null ? DMText.Of("골동품으로") : null,
                    SecondEnabled = goods != null
                });
            }
        }

        /// <summary>"도자기 찻잔 2, 유리 랜턴": what is about to be gone, by name.</summary>
        static string NamesOf(List<DMMerchantItem> goods) =>
            string.Join(", ", goods.GroupBy(item => item.Name).Select(same => same.Count() > 1 ? $"{DMText.Of(same.Key)} {same.Count()}" : DMText.Of(same.Key)));

        public void PressSecond(int card)
        {
            List<DMMerchantItem> goods = card == workshop.LevelOf(facility) && card < facility.levels.Count
                ? DMGoodsForWork.Pick(workshop.Rules, workshop.Items, facility.levels[card].cost) : null;
            if (goods != null)
            {
                workshop.RepairWithRpc((byte)workshop.Rules.facilities.IndexOf(facility), (byte)card, goods.Select(item => item.Id).ToArray());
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
