using System;
using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>The ledger with the payment box: the open bill, what comes next, (host) starting over, and this player's records.</summary>
    public class DMLedgerPage : IDMStationPage
    {
        readonly DMWorkshop workshop;
        readonly Action askStartOver;
        readonly Action openAntiques;

        /// <param name="askStartOver">Asks the player first; the ledger itself never throws a run away.</param>
        /// <param name="openAntiques">Turns to the book of antiques.</param>
        public DMLedgerPage(DMWorkshop workshop, Action askStartOver, Action openAntiques)
        {
            this.openAntiques = openAntiques;
            this.workshop = workshop;
            this.askStartOver = askStartOver;
        }

        public string Title => workshop.Rules.paymentsOn ? DMText.Of("장부와 납부함") : DMText.Of("장부");
        public string Body => DMText.With($"지금까지 {workshop.Status.RoundsPlayed}판 · 평판 {workshop.Reputation} · 가진 돈 {workshop.Rules.Money(workshop.Money)}");

        public string Option
        {
            get
            {
                List<DMValuableData> all = DMAntiqueBook.All(workshop.Rules);
                return DMText.With($"골동품 도감 보기 ({DMAntiqueBook.CountKnown(all)} / {all.Count})");
            }
        }

        public bool CanPressOption => true;
        public void PressOption() => openAntiques();

        public void GetCards(List<DMStationCard> cards)
        {
            DMWorkshopStatus status = workshop.Status;
            if (status.Bill > 0)
            {
                bool enough = status.Money >= status.Bill;
                cards.Add(new DMStationCard
                {
                    Title = DMText.Of("오늘은 납부일"),
                    Detail = DMText.With($"{workshop.Rules.Money(status.Bill)}을(를) 내야 다음 꿈으로 갈 수 있다."),
                    Notes = new[] { enough ? DMText.Of("낼 돈이 있다") : "!" + DMText.Of("돈이 모자라다") },
                    Button = DMText.Of("내기"),
                    Enabled = enough
                });
            }
            else if (status.RoundsToPayment == 0)
            {
                cards.Add(new DMStationCard
                {
                    Title = DMText.Of("공방의 돈"),
                    Detail = DMText.Of("번 돈은 모두 공방의 것이다. 시설을 갖추고 장비를 사는 데 쓴다."),
                    Notes = new[] { DMRunForecast.FailureNote(workshop.Rules), DMText.Of("실패해도 공방은 그대로 남는다") }
                });
            }
            else
            {
                cards.Add(new DMStationCard
                {
                    Title = DMText.Of("낼 돈 없음"),
                    Detail = DMText.With($"다음 납부일은 {status.RoundsToPayment}판 뒤, {workshop.Rules.Money(status.NextPayment)}이다. 그날 내지 못하면 공방이 문을 닫는다."),
                    // Unsold antiques do not count on that day: said while there may still be time to sell.
                    Notes = new[]
                    {
                        DMRunForecast.FailureNote(workshop.Rules),
                        DMText.Of("팔지 않은 회수품은 돈으로 치지 않는다")
                    }
                });
            }
            if (workshop.IsServer)
            {
                cards.Add(new DMStationCard
                {
                    Title = DMText.Of("처음부터 다시"),
                    Detail = DMText.Of("재화, 평판, 시설, 회수품, 자수를 모두 지우고 새로 시작한다. 옷은 그대로 남는다."),
                    Notes = Array.Empty<string>(),
                    Button = DMText.Of("새로 시작"),
                    Enabled = true
                });
            }
            // Last, and without a button: Press counts the ones before it.
            cards.Add(DMRecordsCard.Make());
        }

        public void Press(int card)
        {
            if (card == 0)
            {
                workshop.PayBillRpc();
            }
            else if (card == 1 && workshop.IsServer)
            {
                askStartOver();
            }
        }
    }
}
