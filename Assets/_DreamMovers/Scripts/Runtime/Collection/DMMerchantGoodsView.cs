using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The cosmetics in the dealer's carriage, above the antiques to sell. A part beside <see cref="DMMerchantView"/> in the same
    /// window ("goods" in UI_Merchant.uxml): without it the window only buys.
    /// </summary>
    [RequireComponent(typeof(DMMerchantView), typeof(UIDocument))]
    public class DMMerchantGoodsView : MonoBehaviour
    {
        /// <summary>What the row was last made of, so it is only made again when something changed.</summary>
        readonly List<byte> shown = new List<byte>();
        DMMerchantView window;
        VisualElement goods;
        VisualElement list;
        int shownMoney = -1;

        void Start()
        {
            window = GetComponent<DMMerchantView>();
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            goods = root.Q("goods");
            list = root.Q("goods-list");
            goods.style.display = DisplayStyle.None;
        }

        void Update()
        {
            if (!window.IsOpen)
            {
                return;
            }
            DMCosmeticExchange exchange = DMCosmeticExchange.Instance;
            DMWorkshop workshop = DMWorkshop.Instance;
            bool any = exchange != null && workshop != null && exchange.Goods.Count > 0;
            goods.style.display = any ? DisplayStyle.Flex : DisplayStyle.None;
            if (any && (shownMoney != workshop.Money || !IsShown(exchange)))
            {
                Fill(exchange, workshop);
            }
        }

        bool IsShown(DMCosmeticExchange exchange)
        {
            bool same = shown.Count == exchange.Goods.Count;
            for (int i = 0; same && i < shown.Count; i++)
            {
                same = shown[i] == exchange.Goods[i];
            }
            return same;
        }

        void Fill(DMCosmeticExchange exchange, DMWorkshop workshop)
        {
            shown.Clear();
            shownMoney = workshop.Money;
            list.Clear();
            for (int i = 0; i < exchange.Goods.Count; i++)
            {
                byte id = exchange.Goods[i];
                shown.Add(id);
                DMCosmetic cosmetic = DMCosmeticDatabase.Current.Find(id);
                if (cosmetic != null)
                {
                    list.Add(MakeItem(cosmetic, workshop, () => exchange.BuyRpc(id)));
                }
            }
        }

        static VisualElement MakeItem(DMCosmetic cosmetic, DMWorkshop workshop, System.Action buy)
        {
            var item = new Button(buy);
            item.AddToClassList("goods-item");
            var photo = new VisualElement { pickingMode = PickingMode.Ignore };
            photo.AddToClassList("goods-photo");
            RenderTexture picture = DMCosmeticPhotos.Of(cosmetic);
            if (picture != null)
            {
                photo.style.backgroundImage = Background.FromRenderTexture(picture);
            }
            item.Add(photo);
            item.Add(Text(DMText.Of(cosmetic.displayName), "goods-name"));
            item.Add(Text(workshop.Rules.Money(cosmetic.trader.price), "goods-price"));
            item.SetEnabled(workshop.Money >= cosmetic.trader.price && workshop.Status.Bill == 0);
            return item;
        }

        static Label Text(string text, string style)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(style);
            return label;
        }
    }
}
