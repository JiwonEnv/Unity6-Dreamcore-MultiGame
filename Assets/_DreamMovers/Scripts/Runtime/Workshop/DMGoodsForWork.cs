using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Which antiques go into a facility when the workshop builds with them instead of money. Here a cracked one counts as much as
    /// a whole one, so what the merchant pays badly for is used first.
    /// </summary>
    public static class DMGoodsForWork
    {
        /// <summary>What it counts for when it is built in.</summary>
        public static int WorthOf(DMWorkshopRules rules, in DMMerchantItem item) => Mathf.RoundToInt(item.FullValue * rules.goodsWorth);

        public static int WorthOf(DMWorkshopRules rules, IEnumerable<DMMerchantItem> items) => items.Sum(item => WorthOf(rules, item));

        /// <summary>Enough for the cost, and none that could stay; null when all of them together are not enough.</summary>
        public static List<DMMerchantItem> Pick(DMWorkshopRules rules, IReadOnlyList<DMMerchantItem> items, int cost)
        {
            if (rules.goodsWorth <= 0f)
            {
                return null;
            }
            var picked = new List<DMMerchantItem>();
            int sum = 0;
            foreach (DMMerchantItem item in items.Where(i => WorthOf(rules, i) > 0)
                .OrderBy(i => rules.PriceOf(i) / (float)WorthOf(rules, i)).ThenBy(i => i.FullValue).ThenBy(i => i.Id))
            {
                if (sum >= cost)
                {
                    break;
                }
                picked.Add(item);
                sum += WorthOf(rules, item);
            }
            if (sum < cost)
            {
                return null;
            }
            // What the later ones made needless stays, the dearest first.
            foreach (DMMerchantItem item in picked.OrderByDescending(i => rules.PriceOf(i)).ToList())
            {
                int worth = WorthOf(rules, item);
                if (sum - worth >= cost)
                {
                    picked.Remove(item);
                    sum -= worth;
                }
            }
            return picked;
        }
    }
}
