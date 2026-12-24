using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The mirror in the workshop: this player's collection. A tab for each slot, what they have to put on, what is missing as a
    /// shadow with a hint, the challenges, and the doll beside it as it looks now. Everything hangs on this one object:
    /// delete it and the rest goes on. Layouts: UI_Collection.uxml, UI_CollectionTile.uxml, UI_CollectionChallenge.uxml.
    /// </summary>
    [RequireComponent(typeof(DMInteractable), typeof(UIDocument))]
    public class DMCollectionMirror : DMWorkshopScreen, IDMPromptSource
    {
        const int AllTab = -1;

        [SerializeField] VisualTreeAsset tileLayout;
        [SerializeField] VisualTreeAsset challengeLayout;

        readonly List<Button> tabs = new List<Button>();
        DMInteractable interactable;
        VisualElement root;
        VisualElement tabRow;
        VisualElement doll;
        ScrollView list;
        Label count;
        DMDollMirror mirror;
        DMLook shown;
        /// <summary>A slot, <see cref="AllTab"/>, or one past the slots for the challenges.</summary>
        int tab = AllTab;
        bool open;

        static DMCosmeticDatabase All => DMCosmeticDatabase.Current;
        static int ChallengeTab => All.slots.Count;

        public DMInteractable Interactable => interactable;
        public override bool IsOpen => open;
        public string Prompt => DMCollection.FreshCount == 0 ? "거울 보기 · 장식품 도감" : $"거울 보기 · 새 장식품 {DMCollection.FreshCount}개";

        void Awake() => interactable = GetComponent<DMInteractable>();

        void OnEnable()
        {
            // The document makes its elements anew each time it is switched on.
            root = DMScreenScale.Attach(GetComponent<UIDocument>());
            root.style.display = DisplayStyle.None;
            DMUISounds.Attach(root);
            tabRow = root.Q("collection-tabs");
            doll = root.Q("collection-doll");
            list = root.Q<ScrollView>("collection-list");
            count = root.Q<Label>("collection-count");
            root.Q<Button>("collection-close").clicked += AskClose;
            root.Q<Button>("collection-bare").clicked += TakeAllOff;
            MakeTabs();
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
            root.style.display = DisplayStyle.Flex;
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                mirror = new DMDollMirror(560, 840);
                doll.style.backgroundImage = Background.FromRenderTexture(mirror.Picture);
            }
            DMCollection.Changed += Fill;
            ShowTab(AllTab);
        }

        public override void Close()
        {
            open = false;
            root.style.display = DisplayStyle.None;
            DMCollection.Changed -= Fill;
            DMCollection.MarkSeen();
            doll.style.backgroundImage = StyleKeyword.None;
            mirror?.Dispose();
            mirror = null;
        }

        void Update()
        {
            if (!open)
            {
                return;
            }
            mirror?.Tick(DMMyLook.Worn);
            if (!shown.Equals(DMMyLook.Worn))
            {
                Fill();
            }
        }

        // ---- Tabs ----

        void MakeTabs()
        {
            tabRow.Clear();
            tabs.Clear();
            AddTab("전체", AllTab);
            for (int slot = 0; slot < All.slots.Count; slot++)
            {
                AddTab(All.slots[slot].displayName, slot);
            }
            AddTab("도전", ChallengeTab);
        }

        void AddTab(string title, int index)
        {
            var button = new Button(() => ShowTab(index)) { text = title, userData = index };
            button.AddToClassList("collection-tab");
            tabRow.Add(button);
            tabs.Add(button);
        }

        /// <summary>A slot's place in the list, -1 for everything, the number of slots for the challenges.</summary>
        public void ShowTab(int index)
        {
            tab = index;
            foreach (Button button in tabs)
            {
                button.EnableInClassList("collection-tab--on", (int)button.userData == index);
            }
            list.scrollOffset = Vector2.zero;
            Fill();
        }

        // ---- What is on the page ----

        void Fill()
        {
            shown = DMMyLook.Worn;
            count.text = $"{DMCollection.Count} / {All.cosmetics.Count}";
            list.Clear();
            foreach (DMCosmetic cosmetic in All.cosmetics)
            {
                if (cosmetic == null)
                {
                    continue;
                }
                if (tab == ChallengeTab)
                {
                    if (cosmetic.challenge != null)
                    {
                        list.Add(MakeChallenge(cosmetic));
                    }
                }
                else if (tab == AllTab || All.slots.IndexOf(cosmetic.slot) == tab)
                {
                    list.Add(MakeTile(cosmetic));
                }
            }
        }

        VisualElement MakeTile(DMCosmetic cosmetic)
        {
            VisualElement holder = tileLayout.Instantiate();
            holder.AddToClassList("tile-holder");
            bool has = DMCollection.Has(cosmetic);
            bool worn = has && DMCollection.IsWorn(cosmetic);
            ShowPhoto(holder.Q("tile-photo"), cosmetic, has);
            holder.Q<Label>("tile-name").text = has ? cosmetic.displayName : "???";
            holder.Q<Label>("tile-state").text = !has ? cosmetic.Hint() : worn ? "입고 있음" : "눌러서 입기";
            holder.Q("tile-new").style.display = has && DMCollection.IsFresh(cosmetic) ? DisplayStyle.Flex : DisplayStyle.None;
            var tile = holder.Q<Button>("tile");
            tile.EnableInClassList("tile--worn", worn);
            tile.SetEnabled(has);
            tile.clicked += () => Press(cosmetic);
            return holder;
        }

        static void ShowPhoto(VisualElement element, DMCosmetic cosmetic, bool has)
        {
            RenderTexture photo = DMCosmeticPhotos.Of(cosmetic);
            if (photo != null)
            {
                element.style.backgroundImage = Background.FromRenderTexture(photo);
            }
            element.EnableInClassList("tile-photo--missing", !has);
        }

        VisualElement MakeChallenge(DMCosmetic cosmetic)
        {
            VisualElement holder = challengeLayout.Instantiate();
            holder.AddToClassList("challenge-holder");
            DMChallenge challenge = cosmetic.challenge;
            int progress = Mathf.Min(challenge.Progress(DMCollection.Save), challenge.Needed);
            ShowPhoto(holder.Q("challenge-photo"), cosmetic, DMCollection.Has(cosmetic));
            holder.Q<Label>("challenge-goal").text = challenge.Description;
            holder.Q("challenge-fill").style.width = Length.Percent(100f * progress / challenge.Needed);
            holder.Q<Label>("challenge-count").text = $"{progress} / {challenge.Needed}";
            holder.EnableInClassList("challenge--done", progress >= challenge.Needed);
            return holder;
        }

        /// <summary>A tile was pressed: on with it, or off.</summary>
        public void Press(DMCosmetic cosmetic)
        {
            DMCollection.ToggleWorn(cosmetic);
            Fill();
        }

        void TakeAllOff()
        {
            DMLook look = DMMyLook.Worn;
            look.extras = default;
            DMMyLook.Wear(look);
        }
    }
}
