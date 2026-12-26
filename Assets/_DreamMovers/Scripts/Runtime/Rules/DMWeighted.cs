using System;
using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>Drawing one of a list where some come more often than others: weathers, quirks, special requests.</summary>
    public static class DMWeighted
    {
        /// <summary>One of them by weight, or null: with this chance there is one at all. Missing entries and weight 0 never come.</summary>
        public static T Pick<T>(List<T> list, Func<T, float> weight, float chance, Random random) where T : UnityEngine.Object
        {
            float total = 0f;
            foreach (T entry in list)
            {
                total += entry != null ? weight(entry) : 0f;
            }
            if (random.NextDouble() >= chance || total <= 0f)
            {
                return null;
            }
            float at = (float)random.NextDouble() * total;
            foreach (T entry in list)
            {
                if (entry != null && weight(entry) > 0f && (at -= weight(entry)) < 0f)
                {
                    return entry;
                }
            }
            return list.FindLast(entry => entry != null && weight(entry) > 0f);
        }
    }
}
