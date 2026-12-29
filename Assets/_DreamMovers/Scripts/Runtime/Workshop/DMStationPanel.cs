using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The screen behind every station but the merchant's window: a title, a line of text and a row of cards, filled from an
    /// <see cref="IDMStationPage"/>. Layouts are UI_Station.uxml and UI_StationCard.uxml; keep the element names.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class DMStationPanel : MonoBehaviour
    {
        [SerializeField] VisualTreeAsset cardLayout;

        readonly List<DMStationCard> cards = new List<DMStationCard>();
        VisualElement root;
        VisualElement list;
        VisualElement panel;
        Label title;
        Label body;
        Button option;
        DMCountUp money;

        /// <summary>The player pressed the close button.</summary>
        public event Action CloseAsked;

        public IDMStationPage Page { get; private set; }
        public bool IsOpen => Page != null;
        public VisualElement Root => root;
        public IReadOnlyList<DMStationCard> Cards => cards;

        void Awake()
        {
            root = DMScreenScale.Attach(GetComponent<UIDocument>());
            DMUISounds.Attach(root);
            list = root.Q("station-cards");
            panel = root.Q("station-panel");
            title = root.Q<Label>("station-title");
            body = root.Q<Label>("station-body");
            money = new DMCountUp(root.Q<Label>("station-money"), amount => DMWorkshop.Instance != null ? DMWorkshop.Instance.Rules.Money(amount) : string.Empty);
            option = root.Q<Button>("station-option");
            option.clicked += () => Page?.PressOption();
            root.Q<Button>("station-close").clicked += () => CloseAsked?.Invoke();
            root.style.display = DisplayStyle.None;
        }

        public void Open(IDMStationPage page)
        {
            Page?.StopFollowing(Refresh);
            Page = page;
            Page.Follow(Refresh);
            DMMotion.Show(root, true);
            Refresh();
            money.Jump(money.Target);
        }

        void OnDestroy() => Page?.StopFollowing(Refresh);

        public void Close()
        {
            Page?.StopFollowing(Refresh);
            Page = null;
            DMMotion.Show(root, false);
        }

        public void Refresh()
        {
            if (Page == null)
            {
                return;
            }
            title.text = Page.Title;
            body.text = Page.Body;
            option.text = Page.Option ?? string.Empty;
            option.style.display = Page.Option != null ? DisplayStyle.Flex : DisplayStyle.None;
            option.SetEnabled(Page.CanPressOption);
            money.Set(DMWorkshop.Instance != null ? DMWorkshop.Instance.Money : 0);
            cards.Clear();
            Page.GetCards(cards);
            list.Clear();
            list.EnableInClassList("station-cards--many", cards.Count > 4);
            panel.EnableInClassList("station-panel--wide", cards.Count > 8);
            for (int i = 0; i < cards.Count; i++)
            {
                list.Add(MakeCard(cards[i], i));
            }
        }

        VisualElement MakeCard(DMStationCard card, int index)
        {
            VisualElement element = DMScreenTexts.Make(cardLayout);
            element.AddToClassList("station-card-holder");
            element.Q<Label>("card-title").text = card.Title;
            element.Q<Label>("card-detail").text = card.Detail;
            var corner = element.Q<Label>("card-corner");
            corner.text = card.Corner ?? string.Empty;
            corner.style.display = card.Corner != null ? DisplayStyle.Flex : DisplayStyle.None;
            element.EnableInClassList("station-card-holder--locked", card.IsLocked);
            element.EnableInClassList("station-card-holder--chosen", card.IsChosen);
            element.Q("card-button").EnableInClassList("station-button--short", card.IsShort);
            VisualElement icon = element.Q("card-icon");
            icon.style.backgroundImage = new StyleBackground(card.Icon);
            icon.style.display = card.Icon != null ? DisplayStyle.Flex : DisplayStyle.None;
            VisualElement photo = element.Q("card-photo");
            photo.style.backgroundImage = card.Photo != null ? Background.FromRenderTexture(card.Photo) : new StyleBackground(StyleKeyword.None);
            photo.style.display = card.Photo != null ? DisplayStyle.Flex : DisplayStyle.None;
            photo.EnableInClassList("station-card-photo--shadow", card.IsShadow);
            FillLines(element.Q("card-lines"), card.Lines);
            element.Q("card-pay-row").style.display = card.Pay != null ? DisplayStyle.Flex : DisplayStyle.None;
            element.Q<Label>("card-pay").text = card.Pay ?? string.Empty;
            element.Q<Label>("card-pay-side").text = card.PaySide ?? string.Empty;
            VisualElement notes = element.Q("card-notes");
            foreach (string note in card.Notes)
            {
                bool missing = note.StartsWith("!", StringComparison.Ordinal);
                var line = new Label(missing ? note.Substring(1) : note);
                line.AddToClassList("station-note");
                line.EnableInClassList("station-note--missing", missing);
                notes.Add(line);
            }
            Fill(element.Q<Button>("card-button"), card.Button, card.Enabled, () => Page?.Press(index));
            element.Q("card-button").EnableInClassList("dm-primary", !card.IsRisky && !card.IsChosen);
            element.Q("card-button").EnableInClassList("dm-risky", card.IsRisky);
            // Only one of the two stands out.
            element.Q("card-second").EnableInClassList("dm-primary", (card.Button == null || !card.Enabled) && !card.IsChosen);
            Fill(element.Q<Button>("card-second"), card.Second, card.SecondEnabled, () => Page?.PressSecond(index));
            return element;
        }

        static void FillLines(VisualElement holder, DMStationLine[] lines)
        {
            holder.style.display = lines != null && lines.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (lines == null)
            {
                return;
            }
            foreach (DMStationLine line in lines)
            {
                var row = new VisualElement();
                row.AddToClassList("station-line");
                row.EnableInClassList("station-line--extra", line.IsExtra);
                if (line.Kind.HasValue)
                {
                    row.Add(new DMTaskIcon(line.Kind.Value));
                }
                row.Add(Text(line.Text, "station-line-text"));
                row.Add(Text(line.Value, "station-line-value"));
                holder.Add(row);
            }
        }

        static Label Text(string text, string style)
        {
            var label = new Label(text);
            label.AddToClassList(style);
            return label;
        }

        static void Fill(Button button, string text, bool enabled, Action pressed)
        {
            button.style.display = text != null ? DisplayStyle.Flex : DisplayStyle.None;
            button.text = text ?? string.Empty;
            button.SetEnabled(enabled);
            button.clicked += pressed;
        }
    }
}
