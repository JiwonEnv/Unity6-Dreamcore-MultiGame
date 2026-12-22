using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Made-up antiques and money to try the dealer's screen with (Assets/_Sandbox/AntiqueShop). Nothing here is part of the
    /// game's progress: the real workshop brings its own stock and till.
    /// </summary>
    public class DMMerchantSandbox : MonoBehaviour, IDMMerchantStock, IDMMerchantTill
    {
        [SerializeField] DMMerchantView view;
        [Tooltip("값을 매기는 규칙. 다른 규칙 에셋으로 바꿔 끼울 수 있다.")]
        [SerializeField] DMAppraisalRule appraisal;
        [Tooltip("가짜로 채울 골동품 목록.")]
        [SerializeField] DMValuableSet valuables;
        [SerializeField, Min(0)] int startMoney = 500;
        [SerializeField, Range(1, 15)] int itemCount = 9;
        [SerializeField] int seed = 7;

        readonly List<DMMerchantItem> items = new List<DMMerchantItem>();

        public IReadOnlyList<DMMerchantItem> Items => items;
        public int Money { get; private set; }
        public DMMerchantView View => view;

        public event Action StockChanged;
        public event Action MoneyChanged;

        void Start()
        {
            Money = startMoney;
            var random = new System.Random(seed);
            int maxCracks = DMBreakPreset.Default.maxCracks;
            float loss = DMBreakPreset.Default.lossPerCrack;
            for (int i = 0; i < itemCount && i < valuables.Items.Count; i++)
            {
                DMValuableData data = valuables.Items[i];
                int cracks = random.Next(0, maxCracks);
                items.Add(new DMMerchantItem(i, data.displayName, data.value, Mathf.RoundToInt(data.value * (1f - loss * cracks)), cracks, maxCracks));
            }
            view.Open(this, this);
        }

        public int PriceOf(in DMMerchantItem item) => appraisal.Appraise(item);

        public bool Sell(IReadOnlyList<int> itemIds)
        {
            int pay = 0;
            foreach (int id in itemIds)
            {
                int index = items.FindIndex(item => item.Id == id);
                if (index < 0)
                {
                    return false;
                }
                pay += PriceOf(items[index]);
            }
            foreach (int id in itemIds)
            {
                items.RemoveAll(item => item.Id == id);
            }
            Money += pay;
            MoneyChanged?.Invoke();
            StockChanged?.Invoke();
            return true;
        }
    }
}
