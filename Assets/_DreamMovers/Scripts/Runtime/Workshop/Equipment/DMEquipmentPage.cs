using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>The equipment shelf: what is for sale, what it costs, how many the workshop has.</summary>
    public class DMEquipmentPage : IDMStationPage
    {
        readonly DMWorkshop workshop;
        /// <summary>The cards on screen, as places in the catalog.</summary>
        readonly List<int> shown = new List<int>();

        public DMEquipmentPage(DMWorkshop workshop)
        {
            this.workshop = workshop;
        }

        public string Title => "장비 선반";
        public string Body => workshop.Status.Bill > 0 ? "먼저 장부의 돈을 내야 장비를 살 수 있다." : "모두의 돈으로 사서 함께 쓴다. 공방이 문을 닫으면 사라진다.";

        public void GetCards(List<DMStationCard> cards)
        {
            shown.Clear();
            List<DMEquipmentData> items = workshop.Rules.equipment.items;
            for (int i = 0; i < items.Count; i++)
            {
                DMEquipmentData item = items[i];
                if (item == null || !item.forSale)
                {
                    continue;
                }
                shown.Add(i);
                int count = workshop.CountOf(item);
                bool open = DMQuestCondition.AllMet(item.conditions, workshop);
                bool full = count >= item.most;
                bool canPay = workshop.Status.Bill == 0 && workshop.Money >= item.price;
                var notes = new List<string>();
                foreach (DMQuestCondition condition in item.conditions)
                {
                    if (condition != null && !condition.IsMet(workshop))
                    {
                        notes.Add("!" + condition.Describe(workshop));
                    }
                }
                notes.Add((canPay || full ? "" : "!") + workshop.Rules.Money(item.price));
                notes.Add($"가진 것 {count}/{item.most}");
                cards.Add(new DMStationCard
                {
                    Title = item.displayName,
                    Detail = item.description,
                    Notes = notes.ToArray(),
                    Button = full ? "가득 참" : "사기",
                    Enabled = open && !full && canPay
                });
            }
        }

        public void Press(int card)
        {
            if (card < shown.Count)
            {
                workshop.BuyRpc((byte)shown[card]);
            }
        }
    }
}
