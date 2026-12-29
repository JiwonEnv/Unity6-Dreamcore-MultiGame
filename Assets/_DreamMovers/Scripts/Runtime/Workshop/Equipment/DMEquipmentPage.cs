using System.Collections.Generic;
using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>
    /// The equipment shelf: what is for sale, what it costs, how many the workshop has. What the workshop owns and cannot buy
    /// (the old tools) comes first: with no money yet that is all there is to take.
    /// </summary>
    public class DMEquipmentPage : IDMStationPage
    {
        readonly DMWorkshop workshop;
        /// <summary>The cards on screen, as places in the catalog.</summary>
        readonly List<int> shown = new List<int>();

        public DMEquipmentPage(DMWorkshop workshop)
        {
            this.workshop = workshop;
        }

        public string Title => DMText.Of("장비 선반");
        public string Body => workshop.Status.Bill > 0 ? DMText.Of("먼저 장부의 돈을 내야 장비를 살 수 있다.") : DMText.Of("모두의 돈으로 사서 함께 쓴다. 챙긴 것만 꿈에 가져간다.");

        static ulong Me => NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId : 0;

        /// <summary>Which card shows this place in the catalog; -1 when none does.</summary>
        public int CardOf(int item) => shown.IndexOf(item);

        public void GetCards(List<DMStationCard> cards)
        {
            List<DMEquipmentData> items = workshop.Rules.equipment.items;
            shown.Clear();
            Pick(items, false);
            Pick(items, true);
            foreach (int i in shown)
            {
                DMEquipmentData item = items[i];
                int count = workshop.CountOf(item);
                bool open = DMQuestCondition.AllMet(item.conditions, workshop);
                bool full = count >= item.most;
                bool canPay = item.forSale && workshop.Status.Bill == 0 && workshop.Money >= item.price;
                var notes = new List<string>();
                DMLoadouts loadouts = DMLoadouts.Instance;
                bool mine = loadouts != null && loadouts.Carries(Me, i);
                int free = workshop.FreeDreamsLeft(item);
                if (free > 0)
                {
                    notes.Add(DMText.With($"꿈 {free}번 더 공짜로 놓인다"));
                }
                if (item.afterUse == DMEquipmentUse.TakenHome)
                {
                    notes.Add(DMText.Of("들고 나와야 돌아온다. 실패하면 잃는다"));
                }
                foreach (DMQuestCondition condition in item.conditions)
                {
                    if (condition != null && !condition.IsMet(workshop))
                    {
                        notes.Add("!" + condition.Describe(workshop));
                    }
                }
                string risk = open && !full && canPay ? DMRunForecast.PurchaseNote(workshop, item.price) : null;
                if (risk != null)
                {
                    notes.Add(risk);
                }
                int taken = loadouts != null ? loadouts.TakenOf(i) : 0;
                if (taken > 0)
                {
                    notes.Add(DMText.With($"챙긴 사람 {taken}"));
                }
                cards.Add(new DMStationCard
                {
                    Title = DMText.Of(item.displayName),
                    Icon = item.icon,
                    Corner = item.forSale && count <= item.most ? DMText.With($"가진 것 {count}/{item.most}") : DMText.With($"가진 것 {count}"),
                    IsLocked = !open && count == 0,
                    Detail = DMText.Of(item.description),
                    Notes = notes.ToArray(),
                    Button = !item.forSale ? null : full ? DMText.Of("가득 참") : DMText.With($"사기  {workshop.Rules.Money(item.price)}"),
                    Enabled = open && !full && canPay,
                    IsShort = open && !full && !canPay,
                    Second = loadouts == null || count == 0 ? null : mine ? DMText.Of("내려놓기") : DMText.Of("챙기기"),
                    SecondEnabled = mine || (loadouts != null && loadouts.CanTake(Me, i))
                });
            }
        }

        void Pick(List<DMEquipmentData> items, bool forSale)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].forSale == forSale && (forSale || workshop.CountOf(items[i]) > 0))
                {
                    shown.Add(i);
                }
            }
        }

        public void Press(int card)
        {
            if (card < shown.Count)
            {
                workshop.BuyRpc((byte)shown[card]);
            }
        }

        public void PressSecond(int card)
        {
            if (card < shown.Count && DMLoadouts.Instance != null)
            {
                DMLoadouts.Instance.ToggleRpc((byte)shown[card]);
            }
        }

        public void Follow(System.Action changed)
        {
            if (DMLoadouts.Instance != null)
            {
                DMLoadouts.Instance.Changed += changed;
            }
        }

        public void StopFollowing(System.Action changed)
        {
            if (DMLoadouts.Instance != null)
            {
                DMLoadouts.Instance.Changed -= changed;
            }
        }
    }
}
