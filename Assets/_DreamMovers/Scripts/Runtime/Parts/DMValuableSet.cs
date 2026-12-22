using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The antiques of one dream. Each entry is placed once per run; list one twice to place two.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Valuable Set (꿈 하나의 골동품 목록)", fileName = "DMValuableSet_New")]
    public class DMValuableSet : ScriptableObject
    {
        [SerializeField] List<DMValuableData> items = new List<DMValuableData>();

        public IReadOnlyList<DMValuableData> Items => items;

        /// <summary>Copies the list (empty slots skipped), so the caller can shuffle it without touching the asset.</summary>
        public List<DMValuableData> CopyItems() => items.FindAll(item => item != null);

        public int TotalValue
        {
            get
            {
                int total = 0;
                foreach (DMValuableData item in items)
                {
                    total += item != null ? item.value : 0;
                }
                return total;
            }
        }
    }
}
