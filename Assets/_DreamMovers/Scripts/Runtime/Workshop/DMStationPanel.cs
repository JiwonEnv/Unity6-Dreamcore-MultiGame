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
        Label title;
        Label body;
        Label money;

        /// <summary>The player pressed the close button.</summary>
        public event Action CloseAsked;

        public IDMStationPage Page { get; private set; }
        public bool IsOpen => Page != null;
        public IReadOnlyList<DMStationCard> Cards => cards;

        void Awake()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.style.unityFontDefinition = FontDefinition.FromFont(DMHud.KoreanFont);
            DMUISounds.Attach(root);
            list = root.Q("station-cards");
            title = root.Q<Label>("station-title");
            body = root.Q<Label>("station-body");
            money = root.Q<Label>("station-money");
            root.Q<Button>("station-close").clicked += () => CloseAsked?.Invoke();
            root.style.display = DisplayStyle.None;
        }

        public void Open(IDMStationPage page)
        {
            Page = page;
            root.style.display = DisplayStyle.Flex;
            Refresh();
        }

        public void Close()
        {
            Page = null;
            root.style.display = DisplayStyle.None;
        }

        public void Refresh()
        {
            if (Page == null)
            {
                return;
            }
            title.text = Page.Title;
            body.text = Page.Body;
            DMWorkshop workshop = DMWorkshop.Instance;
            money.text = workshop != null ? workshop.Rules.Money(workshop.Money) : string.Empty;
            cards.Clear();
            Page.GetCards(cards);
            list.Clear();
            list.EnableInClassList("station-cards--many", cards.Count > 4);
            for (int i = 0; i < cards.Count; i++)
            {
                list.Add(MakeCard(cards[i], i));
            }
        }

        VisualElement MakeCard(DMStationCard card, int index)
        {
            VisualElement element = cardLayout.Instantiate();
            element.AddToClassList("station-card-holder");
            element.Q<Label>("card-title").text = card.Title;
            element.Q<Label>("card-detail").text = card.Detail;
            VisualElement notes = element.Q("card-notes");
            foreach (string note in card.Notes)
            {
                bool missing = note.StartsWith("!", StringComparison.Ordinal);
                var line = new Label(missing ? note.Substring(1) : note);
                line.AddToClassList("station-note");
                line.EnableInClassList("station-note--missing", missing);
                notes.Add(line);
            }
            var button = element.Q<Button>("card-button");
            button.style.display = card.Button != null ? DisplayStyle.Flex : DisplayStyle.None;
            button.text = card.Button ?? string.Empty;
            button.SetEnabled(card.Enabled);
            button.clicked += () => Page?.Press(index);
            return element;
        }
    }
}
