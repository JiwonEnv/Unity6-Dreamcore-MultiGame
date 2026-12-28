using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// One workshop from the first dream until everything is built, played on paper: the game's own bookkeeping
    /// (<see cref="DMWorkshopBook"/>), quests and antiques, and dice for how the dreams go. Changes nothing in the project.
    /// </summary>
    public class GrowthRun : IDMQuestContext
    {
        /// <summary>By then something is wrong with the costs.</summary>
        public const int LongestRun = 100;

        readonly DMWorkshopRules rules;
        readonly GrowthCrew crew;
        readonly DMWorkshopBook book;
        readonly System.Random random;
        readonly float maxLiftKg;

        /// <summary>After which dream each level was built, in the order it happened.</summary>
        public readonly List<(DMFacilityData Facility, int Level, int Dream)> Built = new List<(DMFacilityData, int, int)>();
        /// <summary>After which dream everything was built.</summary>
        public int Dreams { get; private set; }

        public int Reputation => book.Save.reputation;
        public int PlayerCount => crew.Players;
        public int LevelOf(DMFacilityData facility) => book.LevelOf(facility);
        public int CountOf(DMEquipmentData equipment) => book.CountOf(equipment);

        public GrowthRun(DMWorkshopRules rules, GrowthCrew crew, float maxLiftKg, int seed)
        {
            this.rules = rules;
            this.crew = crew;
            this.maxLiftKg = maxLiftKg;
            random = new System.Random(seed);
            book = new DMWorkshopBook(rules, new DMWorkshopSave());
            book.StartOver();
            int levels = rules.facilities.Sum(f => f.levels.Count);
            while (Built.Count < levels && Dreams < LongestRun)
            {
                Dreams++;
                Dream();
                Visit();
            }
        }

        void Dream()
        {
            var offers = new List<DMSavedOffer>();
            rules.questBoard.Roll(this, random, offers);
            DMQuestData quest = offers.Select(o => rules.questBoard.Find(o.quest)).Where(q => q.IsOpenTo(this)).OrderByDescending(q => q.reward).First();
            bool won = random.NextDouble() < crew.Wins;
            // Each antique lies in the house once. A dream that ends badly ends early.
            int count = Mathf.Max(0, crew.Brings + random.Next(-1, 2));
            List<DMStoredItem> loot = quest.valuables.CopyItems().Where(item => item.massKg <= maxLiftKg * crew.Players)
                .OrderBy(_ => random.Next()).Take(won ? count : count / 2).Select(Stored).ToList();
            book.FinishRound(won, loot, quest);
        }

        DMStoredItem Stored(DMValuableData item) => new DMStoredItem
        {
            name = item.displayName, massKg = item.massKg, fullValue = item.value, remaining = Mathf.RoundToInt(item.value * (1f - crew.Cracks))
        };

        /// <summary>Sells what is there, puts a part aside for equipment, and builds the cheapest thing it can, with money or with antiques.</summary>
        void Visit()
        {
            int before = book.Save.money;
            if (book.MerchantHere)
            {
                book.Sell(book.Save.items.Select(item => item.id).ToList());
            }
            book.Spend(Mathf.RoundToInt((book.Save.money - before) * crew.Equipment));
            while (BuildNext())
            {
            }
        }

        bool BuildNext()
        {
            DMFacilityData facility = rules.facilities.Where(f => LevelOf(f) < f.levels.Count).OrderBy(f => f.levels[LevelOf(f)].cost).FirstOrDefault();
            if (facility == null)
            {
                return false;
            }
            int cost = facility.levels[LevelOf(facility)].cost;
            if (!book.Repair(facility))
            {
                List<DMMerchantItem> goods = DMGoodsForWork.Pick(rules, book.Save.items.Select(item => item.ToMerchantItem()).ToList(), cost);
                if (goods == null || !book.RepairWith(facility, goods.Select(item => item.Id).ToList()))
                {
                    return false;
                }
            }
            Built.Add((facility, LevelOf(facility), Dreams));
            return true;
        }
    }
}
