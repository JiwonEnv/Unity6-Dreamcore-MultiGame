using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The notebook on its stand in the workshop: every monster on the left, the page of the chosen one on the right; one not
    /// met yet is a shadow. Everything hangs on this one object: delete it and the rest goes on. Layout: UI_MonsterBook.uxml.
    /// </summary>
    [RequireComponent(typeof(DMInteractable), typeof(UIDocument))]
    public class DMMonsterStand : DMWorkshopScreen, IDMPromptSource
    {
        const string Unknown = "???";

        [SerializeField] VisualTreeAsset tileLayout;

        DMInteractable interactable;
        VisualElement root;
        ScrollView list;
        ScrollView text;
        VisualElement photo;
        Label count;
        Label title;
        Label kind;
        Label past;
        bool open;

        static List<DMMonsterPage> Pages => DMMonsterPages.Current.pages;

        public DMInteractable Interactable => interactable;
        public override bool IsOpen => open;
        public override VisualElement Root => root;
        public DMMonsterPage Chosen { get; private set; }
        public string Prompt => DMMonsterBook.FreshCount == 0 ? DMText.Of("몬스터 수첩 보기") : DMText.With($"몬스터 수첩 보기 · 새로 적힌 몬스터 {DMMonsterBook.FreshCount}");

        void Awake() => interactable = GetComponent<DMInteractable>();

        void OnEnable()
        {
            // The document makes its elements anew each time it is switched on.
            root = DMScreenScale.Attach(GetComponent<UIDocument>());
            root.style.display = DisplayStyle.None;
            DMUISounds.Attach(root);
            list = root.Q<ScrollView>("book-list");
            text = root.Q<ScrollView>("book-text");
            photo = root.Q("book-photo");
            count = root.Q<Label>("book-count");
            title = root.Q<Label>("book-name");
            kind = root.Q<Label>("book-kind");
            past = root.Q<Label>("book-past");
            root.Q<Button>("book-close").clicked += AskClose;
            interactable.WasUsed += AskOpen;
        }

        void OnDisable()
        {
            interactable.WasUsed -= AskOpen;
            AskClose();
            // The other screens may be gone already (the scene is closing).
            if (open)
            {
                Close();
            }
        }

        void AskOpen()
        {
            if (DMStationScreens.Instance != null)
            {
                DMStationScreens.Instance.Open(this);
            }
        }

        void AskClose()
        {
            if (open && DMStationScreens.Instance != null)
            {
                DMStationScreens.Instance.Close();
            }
        }

        public override void Open()
        {
            open = true;
            DMMotion.Show(root, true);
            // What was written last, else the first one they know.
            Choose(Pages.Find(page => DMMonsterBook.Of(page) is { fresh: true }) ?? Pages.Find(page => DMMonsterBook.Of(page) != null) ?? Pages.Find(page => page != null));
        }

        public override void Close()
        {
            open = false;
            DMMotion.Show(root, false);
        }

        public void Choose(DMMonsterPage page)
        {
            Chosen = page;
            FillPage();
            FillList();
            DMMonsterBook.MarkSeen(page);
        }

        // ---- On the left ----

        void FillList()
        {
            count.text = $"{DMMonsterBook.MetCount} / {Pages.Count}";
            list.Clear();
            foreach (DMMonsterPage page in Pages)
            {
                if (page != null)
                {
                    list.Add(MakeTile(page));
                }
            }
        }

        VisualElement MakeTile(DMMonsterPage page)
        {
            VisualElement holder = DMScreenTexts.Make(tileLayout);
            holder.AddToClassList("tile-holder");
            DMMonsterRecord record = DMMonsterBook.Of(page);
            ShowPhoto(holder.Q("tile-photo"), page, record != null);
            holder.Q<Label>("tile-name").text = record != null ? DMText.Of(page.Title) : Unknown;
            holder.Q<Label>("tile-state").text = record != null ? DMText.Of(page.kind) : DMText.Of("아직 못 만났다");
            holder.Q<Label>("tile-new").text = DMText.Of("새로");
            holder.Q("tile-new").style.display = record is { fresh: true } ? DisplayStyle.Flex : DisplayStyle.None;
            var tile = holder.Q<Button>("tile");
            tile.EnableInClassList("tile--worn", page == Chosen);
            tile.clicked += () => Choose(page);
            return holder;
        }

        static void ShowPhoto(VisualElement element, DMMonsterPage page, bool met)
        {
            RenderTexture picture = DMMonsterPhotos.Of(page);
            element.style.backgroundImage = picture != null ? Background.FromRenderTexture(picture) : new StyleBackground(StyleKeyword.None);
            element.EnableInClassList("tile-photo--missing", !met);
        }

        // ---- On the right ----

        void FillPage()
        {
            text.Clear();
            text.scrollOffset = Vector2.zero;
            DMMonsterRecord record = DMMonsterBook.Of(Chosen);
            title.text = record != null ? DMText.Of(Chosen.Title) : Unknown;
            kind.text = record != null ? DMText.Of(Chosen.kind) : DMText.Of("꿈에서 만나면 여기에 적힌다");
            past.text = record != null ? Past(record) : string.Empty;
            if (Chosen != null)
            {
                ShowPhoto(photo, Chosen, record != null);
            }
            if (record == null)
            {
                return;
            }
            Section(DMText.Of("어떻게 알아챌까"), Turned(Chosen.notices));
            Section(DMText.Of("무엇을 할까"), Turned(Chosen.abilities));
            Section(DMText.Of("어떻게 하면 될까"), Turned(Chosen.answers));
            if (record.reasons.Count > 0)
            {
                Section(DMText.Of("내가 잡힌 까닭"), record.reasons.ConvertAll(why => $"{DMCaughtWords.What(why)}. {DMCaughtWords.Tip(why)}"), "book-line--mine");
            }
        }

        static string Past(DMMonsterRecord record)
        {
            string caught = record.caught > 0 ? DMText.With($"잡힌 횟수 {record.caught}번") : DMText.Of("잡힌 적 없음");
            return record.drivenOff > 0 ? DMText.With($"{caught}\n물리친 횟수 {record.drivenOff}번") : caught;
        }

        static List<string> Turned(List<string> lines) => lines.ConvertAll(DMText.Of);

        void Section(string heading, List<string> lines, string look = null)
        {
            if (lines.Count == 0)
            {
                return;
            }
            AddLabel(heading, "book-heading");
            foreach (string line in lines)
            {
                Label label = AddLabel(line, "book-line");
                if (look != null)
                {
                    label.AddToClassList(look);
                }
            }
        }

        Label AddLabel(string words, string look)
        {
            var label = new Label(words) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(look);
            text.Add(label);
            return label;
        }
    }
}
