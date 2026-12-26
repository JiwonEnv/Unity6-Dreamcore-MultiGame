using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// This player's collection: a tab for each slot, what they have to put on, what is missing as a shadow with a hint, and
    /// the challenges. The same page wherever it is put in a layout (the dressing room, the workshop's mirror); whoever shows
    /// it calls <see cref="Show"/>, <see cref="Tick"/> and <see cref="Hide"/>. Look: UI_Collection.uss.
    /// </summary>
    [UxmlElement]
    public partial class DMCollectionPage : VisualElement
    {
        const int AllTab = -1;

        readonly List<Button> tabs = new List<Button>();
        readonly VisualElement tabRow = new VisualElement { name = "collection-tabs" };
        readonly ScrollView list = new ScrollView { name = "collection-list", horizontalScrollerVisibility = ScrollerVisibility.Hidden };
        DMLook shown;
        /// <summary>A slot, <see cref="AllTab"/>, or one past the slots for the challenges.</summary>
        int tab = AllTab;

        [UxmlAttribute] public VisualTreeAsset tileLayout;
        [UxmlAttribute] public VisualTreeAsset challengeLayout;

        static DMCosmeticDatabase All => DMCosmeticDatabase.Current;
        static int ChallengeTab => All.slots.Count;

        public bool IsShowing { get; private set; }

        /// <summary>The tiles can be chosen with the arrow keys or a gamepad. Off where those keys mean something else.</summary>
        public bool ChooseWithKeys { get; set; } = true;

        /// <summary>How many of all they have.</summary>
        public static string CountText => $"{DMCollection.Count} / {All.cosmetics.Count}";

        /// <summary>The page was filled again: something came in, went on or came off.</summary>
        public event Action Filled;

        public DMCollectionPage()
        {
            AddToClassList("collection-page");
            tabRow.AddToClassList("collection-tabs");
            list.AddToClassList("collection-list");
            list.AddToClassList("dm-pad-first");
            Add(tabRow);
            Add(list);
        }

        public void Show()
        {
            if (IsShowing)
            {
                return;
            }
            IsShowing = true;
            if (tabs.Count == 0)
            {
                MakeTabs();
            }
            DMCollection.Changed += Fill;
            ShowTab(AllTab);
        }

        public void Hide()
        {
            if (!IsShowing)
            {
                return;
            }
            IsShowing = false;
            DMCollection.Changed -= Fill;
            DMCollection.MarkSeen();
        }

        /// <summary>Every frame while it shows: keeps up with clothes changed elsewhere.</summary>
        public void Tick()
        {
            if (IsShowing && !shown.Equals(DMMyLook.Worn))
            {
                Fill();
            }
        }

        // ---- Tabs ----

        void MakeTabs()
        {
            AddTab(DMText.Of("전체"), AllTab);
            for (int slot = 0; slot < All.slots.Count; slot++)
            {
                AddTab(DMText.Of(All.slots[slot].displayName), slot);
            }
            AddTab(DMText.Of("도전"), ChallengeTab);
        }

        void AddTab(string title, int index)
        {
            // No focus: they have keys of their own (StepTab).
            var button = new Button(() => ShowTab(index)) { text = title, userData = index, focusable = false };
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

        /// <summary>The next tab, or the one before; around at the ends.</summary>
        public void StepTab(int step) => ShowTab(DMMyLook.Wrap(tab + 1 + step, tabs.Count) - 1);

        // ---- What is on the page ----

        public void Fill()
        {
            if (!IsShowing)
            {
                return;
            }
            shown = DMMyLook.Worn;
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
            Filled?.Invoke();
        }

        VisualElement MakeTile(DMCosmetic cosmetic)
        {
            VisualElement holder = DMScreenTexts.Make(tileLayout);
            holder.AddToClassList("tile-holder");
            bool has = DMCollection.Has(cosmetic);
            bool worn = has && DMCollection.IsWorn(cosmetic);
            ShowPhoto(holder.Q("tile-photo"), cosmetic, has);
            holder.Q<Label>("tile-name").text = has ? DMText.Of(cosmetic.displayName) : "???";
            holder.Q<Label>("tile-state").text = !has ? cosmetic.Hint() : worn ? DMText.Of("입고 있음") : DMText.Of("눌러서 입기");
            holder.Q("tile-new").style.display = has && DMCollection.IsFresh(cosmetic) ? DisplayStyle.Flex : DisplayStyle.None;
            var tile = holder.Q<Button>("tile");
            tile.focusable = ChooseWithKeys;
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
            VisualElement holder = DMScreenTexts.Make(challengeLayout);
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
    }
}
