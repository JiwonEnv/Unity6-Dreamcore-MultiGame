using System;
using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>The ledger with the payment box: the open bill, what comes next, and (host) starting over.</summary>
    public class DMLedgerPage : IDMStationPage
    {
        readonly DMWorkshop workshop;
        readonly Action askStartOver;

        /// <param name="askStartOver">Asks the player first; the ledger itself never throws a run away.</param>
        public DMLedgerPage(DMWorkshop workshop, Action askStartOver)
        {
            this.workshop = workshop;
            this.askStartOver = askStartOver;
        }

        public string Title => workshop.Rules.paymentsOn ? "장부와 납부함" : "장부";
        public string Body => $"지금까지 {workshop.Status.RoundsPlayed}판 · 평판 {workshop.Reputation} · 가진 돈 {workshop.Rules.Money(workshop.Money)}";

        public void GetCards(List<DMStationCard> cards)
        {
            DMWorkshopStatus status = workshop.Status;
            if (status.Bill > 0)
            {
                bool enough = status.Money >= status.Bill;
                cards.Add(new DMStationCard
                {
                    Title = "오늘은 납부일",
                    Detail = $"{workshop.Rules.Money(status.Bill)}을(를) 내야 다음 꿈으로 갈 수 있다.",
                    Notes = new[] { enough ? "낼 돈이 있다" : "!돈이 모자라다" },
                    Button = "내기",
                    Enabled = enough
                });
            }
            else if (status.RoundsToPayment == 0)
            {
                cards.Add(new DMStationCard
                {
                    Title = "갚을 돈 없음",
                    Detail = "번 돈은 모두 공방의 것이다. 시설을 고치고 장비를 사는 데 쓴다.",
                    Notes = new[] { DMRunForecast.FailureNote(workshop.Rules), "실패해도 공방은 그대로 남는다" }
                });
            }
            else
            {
                cards.Add(new DMStationCard
                {
                    Title = "낼 돈 없음",
                    Detail = $"다음 납부일은 {status.RoundsToPayment}판 뒤, {workshop.Rules.Money(status.NextPayment)}이다. 그날 내지 못하면 공방이 문을 닫는다.",
                    // Unsold antiques do not count on that day: said while there may still be time to sell.
                    Notes = new[]
                    {
                        DMRunForecast.FailureNote(workshop.Rules),
                        "팔지 않은 회수품은 돈으로 치지 않는다"
                    }
                });
            }
            if (workshop.IsServer)
            {
                cards.Add(new DMStationCard
                {
                    Title = "처음부터 다시",
                    Detail = "재화, 평판, 수리, 회수품을 모두 지우고 새로 시작한다. 옷은 그대로 남는다.",
                    Notes = Array.Empty<string>(),
                    Button = "새로 시작",
                    Enabled = true
                });
            }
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
