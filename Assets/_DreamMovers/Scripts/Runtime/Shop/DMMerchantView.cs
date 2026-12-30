using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The antique dealer's trade screen: the dream carriage has stopped outside and the dealer trades through the window.
    /// Pick antiques, see what they fetch, sell. It knows nothing about storage or money: open it with any
    /// <see cref="IDMMerchantStock"/> and <see cref="IDMMerchantTill"/>. Layouts are UI_Merchant.uxml and
    /// UI_MerchantItem.uxml; keep the element names when redesigning them.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class DMMerchantView : MonoBehaviour
    {
        [SerializeField] VisualTreeAsset itemLayout;
        [SerializeField] string greeting = "오늘은 어떤 꿈을 건져 왔나?";
        [SerializeField] string thanks = "좋은 물건이야. 또 보자고.";
        [SerializeField] string nothingLeft = "팔 물건이 없군. 다음에 다시 오지.";

        [Tooltip("창문을 열면 물건을 하나씩 보고 값을 매긴다. 다음 물건으로 넘어가는 시간(초). 0이면 바로 모두 보인다.")]
        [SerializeField, Range(0f, 1f)] float appraiseEvery = 0.22f;
        [Tooltip("물건이 많아도 이 시간(초) 안에 모두 매긴다.")]
        [SerializeField, Range(0f, 10f)] float appraiseAtMost = 2.5f;

        /// <summary>He has looked at these: their price is told at once.</summary>
        readonly HashSet<int> appraised = new HashSet<int>();
        readonly HashSet<int> selected = new HashSet<int>();
        readonly List<int> order = new List<int>();
        IDMMerchantStock stock;
        IDMMerchantTill till;
        VisualElement root;
        ScrollView list;
        Label speech;
        DMCountUp money;
        VisualElement nothing;
        Label total;
        Label count;
        Label timeLeft;
        Button sell;
        Button selectAll;

        /// <summary>The player closed the window.</summary>
        public event Action Closed;

        public bool IsOpen => stock != null;
        public VisualElement Root => root;
        public int SelectedCount => selected.Count;
        public int SelectedTotal { get; private set; }

        void Awake()
        {
            root = DMScreenScale.Attach(GetComponent<UIDocument>());
            DMUISounds.Attach(root);
            list = root.Q<ScrollView>("items");
            speech = root.Q<Label>("speech");
            money = new DMCountUp(root.Q<Label>("money"), amount => amount.ToString("N0"));
            nothing = root.Q("nothing");
            total = root.Q<Label>("total");
            count = root.Q<Label>("count");
            timeLeft = root.Q<Label>("time-left");
            sell = root.Q<Button>("sell");
            selectAll = root.Q<Button>("select-all");
            sell.clicked += () => SellSelected();
            selectAll.clicked += ToggleAll;
            root.Q<Button>("close").clicked += Close;
            root.style.display = DisplayStyle.None;
        }

        void OnDestroy() => Unhook();

        public void Open(IDMMerchantStock newStock, IDMMerchantTill newTill)
        {
            Unhook();
            stock = newStock ?? throw new ArgumentNullException(nameof(newStock));
            till = newTill ?? throw new ArgumentNullException(nameof(newTill));
            stock.StockChanged += Rebuild;
            till.MoneyChanged += ShowMoney;
            selected.Clear();
            DMMotion.Show(root, true);
            speech.text = stock.Items.Count > 0 ? DMText.Of(greeting) : DMText.Of(nothingLeft);
            Rebuild();
            money.Jump(till.Money);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }
            Unhook();
            DMMotion.Show(root, false);
            Closed?.Invoke();
        }

        /// <summary>How long the merchant still waits; empty for no hurry.</summary>
        public void ShowTimeLeft(string text)
        {
            if (timeLeft != null && timeLeft.text != text)
            {
                timeLeft.text = text;
            }
        }

        void Unhook()
        {
            if (stock != null)
            {
                stock.StockChanged -= Rebuild;
                till.MoneyChanged -= ShowMoney;
            }
            stock = null;
            till = null;
        }

        public void SetSelected(int id, bool value)
        {
            if (value ? selected.Add(id) : selected.Remove(id))
            {
                Refresh();
            }
        }

        void ToggleAll()
        {
            bool all = selected.Count < stock.Items.Count;
            selected.Clear();
            if (all)
            {
                foreach (DMMerchantItem item in stock.Items)
                {
                    selected.Add(item.Id);
                }
            }
            Refresh();
        }

        /// <summary>Sells what is selected; the stock's own change event redraws the list.</summary>
        public bool SellSelected()
        {
            if (!IsOpen || selected.Count == 0)
            {
                return false;
            }
            order.Clear();
            order.AddRange(selected);
            if (!till.Sell(order))
            {
                return false;
            }
            speech.text = DMText.Of(thanks);
            return true;
        }

        void Rebuild()
        {
            list.Clear();
            // Whatever was sold is no longer selected.
            var here = new HashSet<int>();
            int unseen = 0;
            foreach (DMMerchantItem item in stock.Items)
            {
                unseen += appraised.Contains(item.Id) ? 0 : 1;
            }
            float every = Mathf.Min(appraiseEvery, appraiseAtMost / Mathf.Max(1, unseen));
            float at = 0f;
            foreach (DMMerchantItem item in stock.Items)
            {
                here.Add(item.Id);
                VisualElement row = MakeRow(item);
                list.Add(row);
                if (appraised.Add(item.Id) && every > 0f)
                {
                    at += every;
                    Appraise(row, at);
                }
            }
            selected.IntersectWith(here);
            bool empty = here.Count == 0;
            nothing.style.display = empty ? DisplayStyle.Flex : DisplayStyle.None;
            list.style.display = empty ? DisplayStyle.None : DisplayStyle.Flex;
            Refresh();
        }

        VisualElement MakeRow(DMMerchantItem item)
        {
            VisualElement row = DMScreenTexts.Make(itemLayout);
            row.userData = item.Id;
            row.Q<Label>("item-name").text = DMText.Of(item.Name);
            row.Q<DMPips>("item-cracks").Set(item.Cracks, item.MaxCracks);
            var full = row.Q<Label>("item-full");
            int price = till.PriceOf(item);
            // What its cracks cost it.
            full.text = price < item.FullValue ? DMText.With($"금 −{item.FullValue - price:N0}") : string.Empty;
            row.Q<Label>("item-price").text = price.ToString("N0");
            int id = item.Id;
            row.Q<Button>("item").clicked += () => SetSelected(id, !selected.Contains(id));
            return row;
        }

        /// <summary>The price stays covered until he has looked at it.</summary>
        static void Appraise(VisualElement row, float after)
        {
            row.AddToClassList("item--unseen");
            row.schedule.Execute(() =>
            {
                row.RemoveFromClassList("item--unseen");
                DMMotion.Pop(row.Q("item-price"));
            }).StartingIn((long)(after * 1000f));
        }

        void Refresh()
        {
            SelectedTotal = 0;
            foreach (DMMerchantItem item in stock.Items)
            {
                if (selected.Contains(item.Id))
                {
                    SelectedTotal += till.PriceOf(item);
                }
            }
            foreach (VisualElement row in list.Children())
            {
                row.EnableInClassList("item--selected", selected.Contains((int)row.userData));
            }
            total.text = SelectedTotal.ToString("N0");
            count.text = DMText.With($"{selected.Count}개 고름");
            sell.SetEnabled(selected.Count > 0);
            selectAll.text = stock.Items.Count > 0 && selected.Count == stock.Items.Count ? DMText.Of("모두 빼기") : DMText.Of("모두 고르기");
            selectAll.SetEnabled(stock.Items.Count > 0);
        }

        void ShowMoney() => money.Set(till.Money);
    }
}
