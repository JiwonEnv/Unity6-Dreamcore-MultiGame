using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The in-game HUD's UI Toolkit part: tasks, stability (with a time limit) and the way out at the top, a tag on every antique nearby, a
    /// card for the one in hand or aimed at, and the dream stir warning. Layouts are UI_Hud.uxml and UI_PriceTag.uxml,
    /// colors and fonts UI_Palette.uss (Art/UI/Hud); this only finds elements by name, so they can be redesigned in
    /// UI Builder. Texts are rewritten only when their numbers change.
    /// After the camera has moved (order), so tags do not trail behind it.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(UIDocument))]
    public class DMHudView : MonoBehaviour
    {
        static DMHudView instance;

        [SerializeField] VisualTreeAsset priceTagLayout;
        [Tooltip("이 거리(m)보다 가까운 골동품에만 가격표가 보인다.")]
        [SerializeField] float tagDistance = 7f;
        [Tooltip("시간 표시가 붉게 바뀌는 때.")]
        [SerializeField] DMRoundSettings settings;

        readonly List<DMTaskRow> tasks = new List<DMTaskRow>();
        readonly List<DMPriceTagView> tags = new List<DMPriceTagView>();
        VisualElement root;
        VisualElement roundPanel;
        VisualElement taskList;
        VisualElement stabilityFill;
        Label stabilityText;
        Label brokenText;
        VisualElement escapePanel;
        Label escapeText;
        VisualElement tagLayer;
        VisualElement card;
        VisualElement cardAnchor;
        Label cardName;
        Label cardValue;
        Label cardCracks;
        Label cardHeavy;
        Label cardKeys;
        VisualElement stir;
        Label stirText;

        int shownSeconds = -1;
        int shownPercent = -1;
        int shownBroken = -1;
        int shownEscape = -1;
        int shownCard;
        /// <summary>Item grabs seen since the game was started; the grab key is only told to someone new.</summary>
        static int grabs;
        const int GrabsToLearn = 3;
        bool wasHeld;
        float keysAt = -10f;
        DMHudMoments moments;
        bool wasEscapeOpen;

        /// <summary>The toolkit HUD is in this scene and drawing, so the IMGUI one leaves those parts to it.</summary>
        public static bool IsShowing => instance != null && instance.root != null;

        /// <summary>The layout's root (tests).</summary>
        public VisualElement Root => root;

        /// <summary>This antique has its tag up now.</summary>
        public bool HasTag(DMValuable item) => tags.Exists(t => t.Item == item);

        void Awake() => instance = this;

        void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        void Start()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.style.unityFontDefinition = FontDefinition.FromFont(DMHud.KoreanFont);
            root.pickingMode = PickingMode.Ignore;
            // Never in the way of a menu's buttons.
            root.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            roundPanel = root.Q("round");
            taskList = root.Q("tasks");
            stabilityFill = root.Q("stability-fill");
            stabilityText = root.Q<Label>("stability-text");
            brokenText = root.Q<Label>("broken-text");
            escapePanel = root.Q("escape");
            escapeText = root.Q<Label>("escape-text");
            tagLayer = root.Q("tags");
            card = root.Q("card");
            cardAnchor = card.parent;
            cardName = root.Q<Label>("card-name");
            cardValue = root.Q<Label>("card-value");
            cardCracks = root.Q<Label>("card-cracks");
            cardHeavy = root.Q<Label>("card-heavy");
            cardKeys = root.Q<Label>("card-keys");
            stir = root.Q("stir");
            stirText = root.Q<Label>("stir-text");
            moments = new DMHudMoments(root.Q("news"), root.Q("notes"));
        }

        static void Show(VisualElement element, bool visible)
        {
            DisplayStyle wanted = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (element.style.display != wanted)
            {
                element.style.display = wanted;
            }
        }

        void LateUpdate()
        {
            DMGameState state = DMGameState.Instance;
            bool playing = state != null && state.RoundState == DMRoundState.Playing;
            // The tasks stay up under the result, too.
            bool inDream = playing || (state != null && (state.RoundState == DMRoundState.Success || state.RoundState == DMRoundState.Failed));
            // Behind a pop-up the HUD stays (it is drawn below it); behind a menu screen it does not.
            bool menu = DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current != DMOutGameScreen.None;
            bool visible = inDream && !menu && !DMOutGameUI.CoversScreen;
            Show(root, visible);
            if (playing)
            {
                moments.Watch(state);
            }
            if (!visible)
            {
                wasEscapeOpen &= playing;
                return;
            }
            UpdateRound(state);
            UpdateEscape(state);
            UpdateTags();
            UpdateCard();
            moments.Draw(DMViewCamera.Instance != null ? DMViewCamera.Instance.Camera : null);
            DMDreamStir dream = DMDreamStir.Instance;
            bool stirring = playing && dream != null && dream.IsStirring;
            Show(stir, stirring);
            if (stirring && stirText.text != dream.Settings.warningText)
            {
                stirText.text = dream.Settings.warningText;
            }
        }

        void UpdateRound(DMGameState state)
        {
            while (tasks.Count < state.Objectives.Count)
            {
                var row = new DMTaskRow();
                tasks.Add(row);
                taskList.Add(row);
            }
            for (int i = 0; i < tasks.Count; i++)
            {
                bool used = i < state.Objectives.Count;
                Show(tasks[i], used);
                if (used)
                {
                    tasks[i].Set(state.Objectives[i]);
                }
            }
            UpdateStability(state);
            if (state.BrokenValue != shownBroken)
            {
                shownBroken = state.BrokenValue;
                brokenText.text = $"깨뜨린 금액 {shownBroken:N0}";
                Show(brokenText, shownBroken > 0);
            }
        }

        /// <summary>How long the dream lasts, only when it has a time limit.</summary>
        void UpdateStability(DMGameState state)
        {
            Show(stabilityText, state.HasTimeLimit);
            Show(stabilityFill.parent, state.HasTimeLimit);
            if (!state.HasTimeLimit)
            {
                return;
            }
            int seconds = Mathf.CeilToInt(state.RemainingSeconds);
            int percent = Mathf.CeilToInt(state.Stability * 100f);
            // Once the round is over the clock reads 0: keep what was left when it ended.
            bool counting = state.RoundState == DMRoundState.Playing || shownSeconds <= 1;
            if (counting && (seconds != shownSeconds || percent != shownPercent))
            {
                shownSeconds = seconds;
                shownPercent = percent;
                stabilityText.text = $"꿈 안정도 {percent}%  ·  깨기까지 {seconds / 60}:{seconds % 60:00}";
                stabilityFill.style.width = Length.Percent(percent);
                roundPanel.EnableInClassList("round--hurry", seconds <= settings.hurrySeconds);
            }
        }

        void UpdateEscape(DMGameState state)
        {
            DMEscapePoint point = DMEscapePoint.Instance;
            bool open = state.RoundState == DMRoundState.Playing && state.EscapeOpen && point != null && point.Settings != null;
            Show(escapePanel, open);
            if (open && !wasEscapeOpen)
            {
                DMHud.ShowMessage(point.Settings.openedText);
                shownEscape = -1;
            }
            wasEscapeOpen = open;
            int counts = state.EscapeInside * 100 + state.EscapeNeeded;
            if (open && counts != shownEscape)
            {
                shownEscape = counts;
                escapeText.text = $"{point.Settings.gatherText}  {state.EscapeInside}/{state.EscapeNeeded}";
            }
        }

        void UpdateTags()
        {
            Camera view = DMViewCamera.Instance != null ? DMViewCamera.Instance.Camera : null;
            int used = 0;
            if (view != null && root.panel != null)
            {
                Vector3 eye = view.transform.position;
                Vector3 ahead = view.transform.forward;
                // The card tells everything about the one in hand.
                DMValuable inHand = DMDoll.Local != null ? DMDoll.Local.Grab.HeldValuable : null;
                for (int i = 0; i < DMValuable.All.Count; i++)
                {
                    DMValuable item = DMValuable.All[i];
                    Vector3 at = item.transform.position + Vector3.up * (item.Size.magnitude * 0.5f + 0.2f);
                    Vector3 to = at - eye;
                    // A weapon in a friend's hand needs no name either.
                    bool inAnyHand = item == inHand || (item is IDMHandTool && item.NumHolders > 0);
                    if (inAnyHand || to.sqrMagnitude > tagDistance * tagDistance || Vector3.Dot(to, ahead) <= 0.05f
                        || IsBehindFriend(eye, at))
                    {
                        continue;
                    }
                    if (used == tags.Count)
                    {
                        tags.Add(new DMPriceTagView(priceTagLayout, tagLayer));
                    }
                    DMPriceTagView tag = tags[used++];
                    tag.Set(item, DMGameState.Instance.Wants(item));
                    tag.MoveTo(RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, at, view));
                }
            }
            for (int i = used; i < tags.Count; i++)
            {
                tags[i].Hide();
            }
        }

        /// <summary>Written over a friend's body, a price would read as theirs.</summary>
        static bool IsBehindFriend(Vector3 eye, Vector3 point)
        {
            foreach (DMDoll doll in DMDoll.All)
            {
                if (doll != null && !doll.IsOwner && doll.Covers(eye, point))
                {
                    return true;
                }
            }
            return false;
        }

        void UpdateCard()
        {
            DMDoll doll = DMDoll.Local;
            DMValuable item = doll != null ? doll.Grab.HeldValuable : null;
            bool held = item != null;
            if (held && !wasHeld)
            {
                grabs++;
            }
            wasHeld = held;
            cardAnchor.EnableInClassList("card-anchor--held", held);
            if (!held && doll != null)
            {
                item = doll.Grab.TraceForValuable();
            }
            Show(card, item != null);
            if (item == null)
            {
                shownCard = 0;
                return;
            }
            bool wanted = DMGameState.Instance.Wants(item);
            var tool = item as IDMHandTool;
            // Everything the card shows, in one number: rewritten only when one of them changes.
            int now = System.HashCode.Combine(item.GetInstanceID(), item.CurrentValue, item.Cracks, item.NumHolders, held, item.ShowsPrice, System.HashCode.Combine(item.Padding, item.IsStrapped, wanted, held && IsOverMusicBox(item), tool?.Status));
            // The keys can be changed in the settings: looked up once a second, not every frame.
            if (now == shownCard && Time.unscaledTime - keysAt < 1f)
            {
                return;
            }
            shownCard = now;
            bool ball = item is DMCottonBall;
            cardName.text = ball ? $"{item.DisplayName}  ·  탈출 지점에 놓으면 부활" : wanted ? $"★ {item.DisplayName}  ·  이 꿈의 할 일" : item.DisplayName;
            bool priced = !ball && item.ShowsPrice;
            Show(cardValue, priced);
            Show(cardCracks, (priced && item.MaxCracks > 0) || tool?.Status != null);
            if (priced)
            {
                cardValue.text = item.CurrentValue.ToString("N0");
                cardCracks.text = (item.IsSturdy ? "깨지지 않는다" : $"금 {item.Cracks}/{item.MaxCracks}") + (item.Padding > 0 ? $"  ·  포장 {item.Padding}" : "") + (item.IsStrapped ? "  ·  끈" : "");
                cardCracks.EnableInClassList("card-cracks--hurt", item.Cracks > 0);
            }
            else if (tool != null)
            {
                cardCracks.text = tool.Status ?? "";
                cardCracks.EnableInClassList("card-cracks--hurt", false);
            }
            // Tell players up front that one of them cannot lift it alone.
            int needed = item.PeopleNeeded(doll.Grab.MaxLiftKg);
            Show(cardHeavy, needed > 1);
            if (needed > 1)
            {
                cardHeavy.text = $"무거움: {needed}명 필요 (지금 {item.NumHolders}명)";
            }
            keysAt = Time.unscaledTime;
            bool letGo = held && IsOverMusicBox(item);
            string keys = tool != null ? ToolText(tool, held) : letGo ? LetGoText(item, ball) : held ? HeldText(doll, item, ball)
                : grabs < GrabsToLearn ? $"{DMControls.KeyName(DMControls.Grab)} 누르고 있기: 잡기" : null;
            Show(cardKeys, keys != null);
            cardKeys.text = keys ?? "";
            cardKeys.EnableInClassList("card-keys--now", letGo);
        }

        /// <summary>Held where it would count: only letting go is missing.</summary>
        static bool IsOverMusicBox(DMValuable item) =>
            item.CanExtract && DMExtractionZone.Instance != null && DMExtractionZone.Instance.Contains(item.transform.position);

        static string LetGoText(DMValuable item, bool ball)
        {
            string who = item.NumHolders > 1 ? "모두 손을 놓으면" : "손을 놓으면";
            return ball ? $"{who} 다시 일어난다" : $"{who} 납품된다";
        }

        /// <summary>A tool works differently from everything on the thread, so its keys always show.</summary>
        static string ToolText(IDMHandTool tool, bool held)
        {
            string use = DMControls.KeyName(DMControls.Grab);
            return held ? $"{use}: {tool.UseLabel}  ·  {DMControls.KeyName(DMControls.Interact)}: 내려놓기" : $"{use}: 집기";
        }

        static string HeldText(DMDoll doll, DMValuable item, bool ball)
        {
            string text = "휠: 당기기 · 밀기";
            if (doll.Grab.CanRotateHeld)
            {
                text += $"  ·  {DMControls.KeyName(DMControls.Rotate)} 누르고 마우스: 돌리기";
            }
            // Until the first delivery: where it goes.
            return !ball && item.CanExtract && !DMHudMoments.SawDelivery ? $"현관 홀의 오르골 위에 놓으면 납품\n{text}" : text;
        }
    }
}
