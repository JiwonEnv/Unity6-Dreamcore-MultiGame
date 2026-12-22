using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The workshop's bookkeeping: the only place that changes money, reputation, stock, repairs and equipment. Plain code on the save's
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

        public int LevelOf(DMFacilityData facility)
        {
            DMSavedFacility saved = facility != null ? Save.facilities.Find(f => f.key == facility.name) : null;
            return saved != null ? Mathf.Clamp(saved.level, 0, facility.levels.Count) : 0;
        }

        /// <summary>
        /// A dream is over. Success: the loot goes into the storage and the quest pays. Failure: the loot is gone and the
        /// dolls have to be sewn up. Then the calendar moves on: the merchant may come, a payment may be due. What cannot be
        /// paid right then ends the run, and the caller starts it over. The merchant only buys: unsold stock never counts.
        /// </summary>
        public DMRoundSettlement FinishRound(bool success, IReadOnlyList<DMStoredItem> loot, DMQuestData quest)
        {
            Save.roundsPlayed++;
            Save.merchantDay = Save.roundsPlayed % rules.merchantEveryRounds == 0;
            Save.workshopSeconds = 0f;
            Save.paymentDay = false;
            int reputationBefore = Save.reputation;
            var result = new DMRoundSettlement
            {
                Round = Save.roundsPlayed,
                Success = success,
                LootCount = loot.Count,
                LootValue = loot.Sum(item => item.remaining),
                MerchantDay = Save.merchantDay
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
                    result.GameOver = DMGameOverReason.RepairFee;
                }
            }
            result.ReputationChange = Save.reputation - reputationBefore;

            if (Save.roundsPlayed % rules.paymentEveryRounds == 0)
            {
                Save.paymentDay = true;
                Save.bill = rules.PaymentAmount(Save.paymentsMade);
                if (result.GameOver == DMGameOverReason.None && Save.bill > Save.money)
                {
                    result.GameOver = DMGameOverReason.Payment;
                }
            }
            result.PaymentDay = Save.paymentDay;
            result.Bill = Save.bill;
            result.Money = Save.money;
            return result;
        }

        bool MerchantArrived => Save.merchantDay && Save.workshopSeconds >= rules.merchantArrivesAt;
        bool MerchantLeft => rules.merchantLeavesAt > 0f && Save.workshopSeconds >= rules.merchantLeavesAt;
        public bool MerchantHere => MerchantArrived && !MerchantLeft;
        /// <summary>He comes on this visit, but is not here yet.</summary>
        public bool MerchantOnHisWay => Save.merchantDay && !MerchantArrived;

        /// <summary>Until he comes, or while he is here until he goes. 0 when there is nothing to wait for.</summary>
        public float MerchantSeconds => MerchantOnHisWay ? rules.merchantArrivesAt - Save.workshopSeconds
            : MerchantHere && rules.merchantLeavesAt > 0f ? rules.merchantLeavesAt - Save.workshopSeconds : 0f;

        /// <summary>Time goes by in the workshop. True when the merchant just came or went.</summary>
        public bool PassTime(float seconds)
        {
            bool before = MerchantHere;
            Save.workshopSeconds += seconds;
            return MerchantHere != before;
        }

        /// <summary>Sells all of these to the merchant, or nothing when one is not there (sold a moment ago by a friend).</summary>
        public bool Sell(IReadOnlyList<int> ids)
        {
            if (!MerchantHere || ids == null || ids.Count == 0)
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
            Save.paymentDay = false;
            Save.paymentsMade++;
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

        public int CountOf(DMEquipmentData item)
        {
            DMSavedEquipment saved = item != null ? Save.equipment.Find(e => e.key == item.name) : null;
            return saved != null ? Mathf.Max(0, saved.count) : 0;
        }

        /// <summary>One more for everyone's shelf. The context answers the item's conditions.</summary>
        public bool Buy(DMEquipmentData item, IDMQuestContext context)
        {
            if (item == null || rules.equipment == null || !rules.equipment.items.Contains(item) || !item.forSale
                || CountOf(item) >= item.most || !CanSpend(item.price) || !DMQuestCondition.AllMet(item.conditions, context))
            {
                return false;
            }
            Save.money -= item.price;
            DMSavedEquipment saved = Save.equipment.Find(e => e.key == item.name);
            if (saved == null)
            {
                saved = new DMSavedEquipment { key = item.name };
                Save.equipment.Add(saved);
            }
            saved.count = CountOf(item) + 1;
            return true;
        }

        /// <summary>One less: used up or lost in a dream.</summary>
        public void Lose(DMEquipmentData item)
        {
            DMSavedEquipment saved = item != null ? Save.equipment.Find(e => e.key == item.name) : null;
            if (saved != null)
            {
                saved.count = Mathf.Max(0, saved.count - 1);
            }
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
            MerchantHere = MerchantHere,
            MerchantOnHisWay = MerchantOnHisWay,
            // On the day itself the bill says what is due; this is the one after.
            NextPayment = rules.PaymentAmount(Save.paymentsMade + (Save.paymentDay ? 1 : 0)),
            RoundsToPayment = RoundsUntil(rules.paymentEveryRounds, Save.roundsPlayed),
            RoundsToMerchant = RoundsUntil(rules.merchantEveryRounds, Save.roundsPlayed)
        };
    }
}
