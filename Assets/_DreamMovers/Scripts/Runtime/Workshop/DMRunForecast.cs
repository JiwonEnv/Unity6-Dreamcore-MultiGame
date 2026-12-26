namespace DreamMovers
{
    /// <summary>
    /// What the next dream would do to the run with the money there is now: would a failure, or even a win, close the
    /// workshop? The same sums as <see cref="DMWorkshopBook.FinishRound"/> does afterwards (a test compares the two), told
    /// before the player spends or leaves. Unsold antiques do not count there, so not here either. With no fee and no
    /// payments in the rules nothing ever closes it, and only what a failure costs is told.
    /// </summary>
    public readonly struct DMRunForecast
    {
        /// <summary>A failure could not pay the repair fee.</summary>
        public readonly bool FeeMissing;
        /// <summary>The next dream ends on a payment day, and after a failure there is not enough for it.</summary>
        public readonly bool BillMissingAfterFailure;
        /// <summary>Not even the quest's reward would be enough for that payment.</summary>
        public readonly bool BillMissingAfterSuccess;

        public bool FailureEndsTheRun => FeeMissing || BillMissingAfterFailure;

        /// <param name="reward">What the quest pays on success (0 when no quest is meant).</param>
        /// <param name="spend">Money about to be spent first.</param>
        public DMRunForecast(DMWorkshopRules rules, in DMWorkshopStatus status, int reward = 0, int spend = 0)
        {
            int money = status.Money - spend;
            bool billNext = status.RoundsToPayment == 1;
            FeeMissing = money < rules.repairFee;
            BillMissingAfterFailure = billNext && money - rules.repairFee < status.NextPayment;
            BillMissingAfterSuccess = billNext && money + reward < status.NextPayment;
        }

        /// <summary>A warning for a card on the quest board (the "!": <see cref="DMStationCard.Notes"/>), or null. What failing always costs stands once, over the cards.</summary>
        public static string QuestNote(DMWorkshop workshop, int reward)
        {
            DMWorkshopRules rules = workshop.Rules;
            var forecast = new DMRunForecast(rules, workshop.Status, reward);
            string bill = rules.Money(workshop.Status.NextPayment);
            return forecast.BillMissingAfterSuccess ? "!" + DMText.With($"성공해도 납부일 돈({bill})을 내지 못한다. 먼저 회수품을 팔아야 한다")
                : forecast.FeeMissing ? "!" + DMText.With($"실패하면 끝: 수선비({rules.Money(rules.repairFee)})가 모자라다")
                : forecast.BillMissingAfterFailure ? "!" + DMText.With($"실패하면 끝: 납부일 돈({bill})이 모자라다")
                : null;
        }

        /// <summary>What a failed dream costs, in one line.</summary>
        public static string FailureNote(DMWorkshopRules rules)
        {
            string loot = rules.keepsDeliveredOnFailure ? DMText.Of("실패하면 보수와, 납품하지 않은 골동품을 잃는다") : DMText.Of("실패하면 보수와 그 꿈의 회수품을 잃는다");
            return rules.repairFee > 0 ? DMText.With($"{loot}. 수선비 {rules.Money(rules.repairFee)}") : loot;
        }

        /// <summary>For something on sale: null unless buying it is what makes the next failure the last.</summary>
        public static string PurchaseNote(DMWorkshop workshop, int price)
        {
            bool now = new DMRunForecast(workshop.Rules, workshop.Status).FailureEndsTheRun;
            bool after = new DMRunForecast(workshop.Rules, workshop.Status, 0, price).FailureEndsTheRun;
            return after && !now ? "!" + DMText.Of("사면 다음 꿈에 실패할 때 공방이 문을 닫는다") : null;
        }
    }
}
