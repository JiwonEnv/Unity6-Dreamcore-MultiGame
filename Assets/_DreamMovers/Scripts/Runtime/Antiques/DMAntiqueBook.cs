using System.Collections.Generic;
using System.Linq;

namespace DreamMovers
{
    /// <summary>
    /// Which antiques this player has brought home over all runs, kept with their collection (<see cref="DMCollection"/>).
    /// What there is to find is read from the quests, so a new antique has its place here by itself.
    /// </summary>
    public static class DMAntiqueBook
    {
        /// <summary>Every antique a quest of these can have, the cheapest first.</summary>
        public static List<DMValuableData> All(DMWorkshopRules rules) => rules.questBoard == null ? new List<DMValuableData>()
            : rules.questBoard.Quests.Where(quest => quest != null && quest.valuables != null)
                .SelectMany(quest => quest.valuables.CopyItems()).Distinct().OrderBy(antique => antique.value).ThenBy(antique => antique.name).ToList();

        /// <summary>Null when they never brought one.</summary>
        public static DMAntiqueRecord Of(DMValuableData antique) => DMCollection.Save.antiques.Find(record => record.antique == antique.name);

        public static int CountKnown(List<DMValuableData> all) => all.Count(antique => Of(antique) != null);

        public static int FreshCount => DMCollection.Save.antiques.FindAll(record => record.fresh).Count;

        /// <summary>A won dream brought these home.</summary>
        public static void Brought(DMWorkshopRules rules, IEnumerable<DMMerchantItem> items)
        {
            List<DMValuableData> all = All(rules);
            foreach (DMMerchantItem item in items)
            {
                DMValuableData antique = all.Find(a => a.displayName == item.Name);
                if (antique == null)
                {
                    continue;
                }
                DMAntiqueRecord record = Of(antique);
                if (record == null)
                {
                    record = new DMAntiqueRecord { antique = antique.name };
                    DMCollection.Save.antiques.Add(record);
                }
                record.brought++;
            }
            DMCollection.Keep();
        }

        /// <summary>The merchant told their prices. The best one of each kind is kept.</summary>
        public static void Appraised(DMWorkshopRules rules, IEnumerable<DMMerchantItem> items)
        {
            List<DMValuableData> all = All(rules);
            bool better = false;
            foreach (DMMerchantItem item in items)
            {
                DMValuableData antique = all.Find(a => a.displayName == item.Name);
                DMAntiqueRecord record = antique != null ? Of(antique) : null;
                int price = rules.PriceOf(item);
                if (record != null && price > record.best)
                {
                    record.best = price;
                    better = true;
                }
            }
            if (better)
            {
                DMCollection.Keep();
            }
        }

        public static void MarkSeen()
        {
            if (DMCollection.Save.antiques.Exists(record => record.fresh))
            {
                DMCollection.Save.antiques.ForEach(record => record.fresh = false);
                DMCollection.Keep();
            }
        }
    }
}
