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
            if (!rules.paymentsOn)
            {
                // A save from when there still was something to pay.
                Save.bill = 0;
                Save.paymentDay = false;
            }
        }

        public DMWorkshopSave Save { get; private set; }

        /// <summary>A fresh run. Clothes and names are not in here, so they stay.</summary>
        public void StartOver()
        {
            Save = new DMWorkshopSave { started = true, money = rules.startMoney, strength = Save.strength };
            foreach (DMStartEquipment start in rules.startEquipment)
            {
                for (int i = 0; start.item != null && i < start.count; i++)
                {
                    Give(start.item);
                }
            }
        }

        public int LevelOf(DMFacilityData facility)
        {
            DMSavedFacility saved = facility != null ? Save.facilities.Find(f => f.key == facility.name) : null;
            return saved != null ? Mathf.Clamp(saved.level, 0, facility.levels.Count) : 0;
        }

        /// <summary>
        /// A dream is over. Success: the loot goes into the storage and the quest pays. Failure: no reward; whether the loot is
        /// gone and what sewing up the dolls costs is in the rules. Then the calendar moves on: the merchant may come, a
        /// payment may be due. What cannot be paid right then ends the run, and the caller starts it over. The merchant only
        /// buys: unsold stock never counts.
        /// </summary>
        public DMRoundSettlement FinishRound(bool success, IReadOnlyList<DMStoredItem> loot, DMQuestData quest, DMDreamWeather weather = null,
            DMFavor keptFavor = null)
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
            if (success || rules.keepsDeliveredOnFailure)
            {
                foreach (DMStoredItem item in loot)
                {
                    item.id = Save.nextItemId++;
                    Save.items.Add(item);
                }
            }
            if (success)
            {
                if (quest != null)
                {
                    result.Reward = quest.RewardIn(weather, Strength);
                    result.FavorReward = keptFavor != null ? keptFavor.RewardOn(quest.reward) : 0;
                    Save.money += result.Reward + result.FavorReward;
                    Save.reputation += quest.reputationOnSuccess;
                    SewOn(quest);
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

            if (rules.paymentsOn && Save.roundsPlayed % rules.paymentEveryRounds == 0)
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

        /// <summary>One more patch on the quilt; when it is full the oldest goes.</summary>
        void SewOn(DMQuestData quest)
        {
            if (rules.Quilt == null)
            {
                return;
            }
            Save.patches.Add(new DMSavedPatch { quest = quest.name, strength = Strength != null ? Strength.name : string.Empty });
            Save.patches.RemoveRange(0, Mathf.Max(0, Save.patches.Count - rules.Quilt.Most));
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

        public bool Spend(int amount)
        {
            if (!CanSpend(amount))
            {
                return false;
            }
            Save.money -= amount;
            return true;
        }

        public bool Repair(DMFacilityData facility)
        {
            DMFacilityLevel next = NextOf(facility);
            if (next == null || !Spend(next.cost))
            {
                return false;
            }
            Raise(facility);
            return true;
        }

        /// <summary>The next level for these antiques instead of money (<see cref="DMGoodsForWork"/>); nothing when one is not there any more.</summary>
        public bool RepairWith(DMFacilityData facility, IReadOnlyList<int> ids)
        {
            DMFacilityLevel next = NextOf(facility);
            if (next == null || Save.bill > 0 || ids == null || ids.Count == 0)
            {
                return false;
            }
            var chosen = new HashSet<int>(ids);
            List<DMStoredItem> used = Save.items.FindAll(item => chosen.Contains(item.id));
            if (used.Count != chosen.Count || DMGoodsForWork.WorthOf(rules, used.Select(item => item.ToMerchantItem())) < next.cost)
            {
                return false;
            }
            Save.items.RemoveAll(item => chosen.Contains(item.id));
            Raise(facility);
            return true;
        }

        /// <summary>Null when there is none left.</summary>
        DMFacilityLevel NextOf(DMFacilityData facility)
        {
            int level = LevelOf(facility);
            return facility != null && rules.facilities.Contains(facility) && level < facility.levels.Count ? facility.levels[level] : null;
        }

        void Raise(DMFacilityData facility)
        {
            int level = LevelOf(facility);
            DMSavedFacility saved = Save.facilities.Find(f => f.key == facility.name);
            if (saved == null)
            {
                saved = new DMSavedFacility { key = facility.name };
                Save.facilities.Add(saved);
            }
            saved.level = level + 1;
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
            Give(item);
            return true;
        }

        /// <summary>One more, for free.</summary>
        public void Give(DMEquipmentData item)
        {
            DMSavedEquipment saved = Save.equipment.Find(e => e.key == item.name);
            if (saved == null)
            {
                saved = new DMSavedEquipment { key = item.name };
                Save.equipment.Add(saved);
            }
            saved.dreamsLeft = PiecesOf(item);
            saved.count = CountOf(item) + 1;
            if (item.Wears)
            {
                saved.dreamsLeft.Add(item.dreams);
            }
        }

        /// <summary>For something that wears out: the dreams each piece still lasts, the most worn first. Else empty.</summary>
        public List<int> PiecesOf(DMEquipmentData item)
        {
            var pieces = new List<int>();
            if (item == null || !item.Wears)
            {
                return pieces;
            }
            DMSavedEquipment saved = Save.equipment.Find(e => e.key == item.name);
            int count = CountOf(item);
            for (int i = 0; i < count; i++)
            {
                // Pieces the file says nothing about (the number was set later) are as good as new.
                pieces.Add(i < saved.dreamsLeft.Count ? Mathf.Max(1, saved.dreamsLeft[i]) : item.dreams);
            }
            pieces.Sort();
            return pieces;
        }

        /// <summary>One less: used up or lost in a dream.</summary>
        public void Lose(DMEquipmentData item)
        {
            List<int> pieces = PiecesOf(item);
            Lose(item, pieces.Count > 0 ? pieces[0] : 0);
        }

        void Lose(DMEquipmentData item, int left)
        {
            DMSavedEquipment saved = item != null ? Save.equipment.Find(e => e.key == item.name) : null;
            if (saved != null)
            {
                saved.dreamsLeft = PiecesOf(item);
                saved.dreamsLeft.Remove(left);
                saved.count = Mathf.Max(0, saved.count - 1);
            }
        }

        /// <summary>The piece with this many dreams left has been along on one more; after its last it is gone.</summary>
        public void Wear(DMEquipmentData item, int left)
        {
            List<int> pieces = PiecesOf(item);
            int at = pieces.IndexOf(left);
            if (at < 0)
            {
                return;
            }
            if (left <= 1)
            {
                Lose(item, left);
                return;
            }
            pieces[at] = left - 1;
            Save.equipment.Find(e => e.key == item.name).dreamsLeft = pieces;
        }

        static int RoundsUntil(int every, int played) => every - played % every;

        public DMDreamStrength Strength => rules.strengths != null ? rules.strengths.At(rules.strengths.IndexOf(Save.strength)) : null;

        /// <summary>The next in the list, after the last the first again.</summary>
        public void NextStrength()
        {
            DMDreamStrengthSet set = rules.strengths;
            Save.strength = set.At((set.IndexOf(Save.strength) + 1) % set.strengths.Count).name;
        }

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
            NextPayment = rules.paymentsOn ? rules.PaymentAmount(Save.paymentsMade + (Save.paymentDay ? 1 : 0)) : 0,
            RoundsToPayment = rules.paymentsOn ? RoundsUntil(rules.paymentEveryRounds, Save.roundsPlayed) : 0,
            RoundsToMerchant = RoundsUntil(rules.merchantEveryRounds, Save.roundsPlayed),
            Strength = (byte)(rules.strengths != null ? rules.strengths.IndexOf(Save.strength) : 0)
        };
    }
}
