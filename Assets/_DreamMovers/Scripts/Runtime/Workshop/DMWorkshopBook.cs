using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The workshop's bookkeeping: the only place that changes money, reputation, stock and repairs. Plain code on the save's
    /// data and the rules asset, with no scene or network, so every rule can be tested by itself. The host keeps it
    /// (<see cref="DMWorkshop"/>).
    /// </summary>
    public class DMWorkshopBook
    {
        readonly DMWorkshopRules rules;

        public DMWorkshopBook(DMWorkshopRules rules, DMWorkshopSave save)
        {
            this.rules = rules;
            Save = save;
        }

        public DMWorkshopSave Save { get; private set; }

        /// <summary>A fresh run. Clothes and names are not in here, so they stay.</summary>
        public void StartOver()
        {
            Save = new DMWorkshopSave { started = true, money = rules.startMoney };
        }

        public int StockPrice => Save.items.Sum(item => rules.PriceOf(item.ToMerchantItem()));

        public int LevelOf(DMFacilityData facility)
        {
            DMSavedFacility saved = facility != null ? Save.facilities.Find(f => f.key == facility.name) : null;
            return saved != null ? Mathf.Clamp(saved.level, 0, facility.levels.Count) : 0;
        }

        /// <summary>
        /// A dream is over. Success: the loot goes into the storage and the quest pays. Failure: the loot is gone and the
        /// dolls have to be sewn up. Then the calendar moves on: the merchant may come, a payment may be due. What cannot be
        /// paid, not even by selling everything to a merchant who is here, ends the run; the caller starts it over.
        /// </summary>
        public DMRoundSettlement FinishRound(bool success, IReadOnlyList<DMStoredItem> loot, DMQuestData quest)
        {
            Save.roundsPlayed++;
            Save.merchantHere = Save.roundsPlayed % rules.merchantEveryRounds == 0;
            Save.paymentDay = false;
            int reputationBefore = Save.reputation;
            var result = new DMRoundSettlement
            {
                Round = Save.roundsPlayed,
                Success = success,
                LootCount = loot.Count,
                LootValue = loot.Sum(item => item.remaining),
                MerchantHere = Save.merchantHere
            };
            if (success)
            {
                foreach (DMStoredItem item in loot)
                {
                    item.id = Save.nextItemId++;
                    Save.items.Add(item);
                }
                if (quest != null)
                {
                    result.Reward = quest.reward;
                    Save.money += quest.reward;
                    Save.reputation += quest.reputationOnSuccess;
                }
            }
            else
            {
                if (quest != null)
                {
                    Save.reputation = Mathf.Max(0, Save.reputation - quest.reputationLossOnFailure);
                }
                result.RepairFee = rules.repairFee;
                if (Save.money >= rules.repairFee)
                {
                    Save.money -= rules.repairFee;
                }
                else
                {
                    Save.bill += rules.repairFee;
                }
            }
            result.ReputationChange = Save.reputation - reputationBefore;

            int means = Save.money + (Save.merchantHere ? StockPrice : 0);
            if (Save.bill > means)
            {
                result.GameOver = DMGameOverReason.RepairFee;
            }
            if (Save.roundsPlayed % rules.paymentEveryRounds == 0)
            {
                Save.paymentDay = true;
                Save.bill += rules.PaymentAmount(Save.paymentsMade);
                if (result.GameOver == DMGameOverReason.None && Save.bill > means)
                {
                    result.GameOver = DMGameOverReason.Payment;
                }
            }
            result.PaymentDay = Save.paymentDay;
            result.Bill = Save.bill;
            result.Money = Save.money;
            return result;
        }

        /// <summary>Sells all of these to the merchant, or nothing when one is not there (sold a moment ago by a friend).</summary>
        public bool Sell(IReadOnlyList<int> ids)
        {
            if (!Save.merchantHere || ids == null || ids.Count == 0)
            {
                return false;
            }
            var chosen = new HashSet<int>(ids);
            List<DMStoredItem> sold = Save.items.FindAll(item => chosen.Contains(item.id));
            if (sold.Count != chosen.Count)
            {
                return false;
            }
            Save.money += sold.Sum(item => rules.PriceOf(item.ToMerchantItem()));
            Save.items.RemoveAll(item => chosen.Contains(item.id));
            return true;
        }

        public bool PayBill()
        {
            if (Save.bill <= 0 || Save.money < Save.bill)
            {
                return false;
            }
            Save.money -= Save.bill;
            Save.bill = 0;
            if (Save.paymentDay)
            {
                Save.paymentDay = false;
                Save.paymentsMade++;
            }
            return true;
        }

        /// <summary>Spends on anything but the bill. Not while one is open: that money would be missing for it.</summary>
        public bool CanSpend(int amount) => Save.bill == 0 && Save.money >= amount;

        public bool Repair(DMFacilityData facility)
        {
            if (facility == null || !rules.facilities.Contains(facility))
            {
                return false;
            }
            int level = LevelOf(facility);
            if (level >= facility.levels.Count || !CanSpend(facility.levels[level].cost))
            {
                return false;
            }
            Save.money -= facility.levels[level].cost;
            DMSavedFacility saved = Save.facilities.Find(f => f.key == facility.name);
            if (saved == null)
            {
                saved = new DMSavedFacility { key = facility.name };
                Save.facilities.Add(saved);
            }
            saved.level = level + 1;
            return true;
        }

        static int RoundsUntil(int every, int played) => every - played % every;

        public DMWorkshopStatus Status(bool open) => new DMWorkshopStatus
        {
            Open = open,
            Started = Save.started,
            Money = Save.money,
            Reputation = Save.reputation,
            RoundsPlayed = Save.roundsPlayed,
            Bill = Save.bill,
            PaymentDay = Save.paymentDay,
            MerchantHere = Save.merchantHere,
            // On the day itself the bill says what is due; this is the one after.
            NextPayment = rules.PaymentAmount(Save.paymentsMade + (Save.paymentDay ? 1 : 0)),
            RoundsToPayment = RoundsUntil(rules.paymentEveryRounds, Save.roundsPlayed),
            RoundsToMerchant = RoundsUntil(rules.merchantEveryRounds, Save.roundsPlayed)
        };
    }
}
