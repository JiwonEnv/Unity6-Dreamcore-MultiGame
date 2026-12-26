using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The in-game HUD's UI Toolkit part: tasks and the way out at the top, a tag on every antique nearby, a
    /// card for the one in hand or aimed at. Layouts are UI_Hud.uxml and UI_PriceTag.uxml,
    /// colors and sizes in Art/UI/Theme; this only finds elements by name, so they can be redesigned in
    /// UI Builder. Texts are rewritten only when their numbers change.
    /// After the camera has moved (order), so tags do not trail behind it.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(UIDocument))]
    public class DMHudView : MonoBehaviour
    {
        [SerializeField] VisualTreeAsset priceTagLayout;
        [Tooltip("이 거리(m)보다 가까운 골동품에만 가격표가 보인다.")]
        [SerializeField] float tagDistance = 7f;

        readonly List<DMTaskRow> tasks = new List<DMTaskRow>();
        readonly List<DMPriceTagView> tags = new List<DMPriceTagView>();
        VisualElement root;
        VisualElement taskList;
        Label brokenText;
        VisualElement news;
        Label weatherName;
        DMFavorLine favorLine;
        DMPlaceLine placeLine;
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

        /// <summary>The layout's root (tests).</summary>
        public VisualElement Root => root;

        /// <summary>This antique has its tag up now.</summary>
        public bool HasTag(DMValuable item) => tags.Exists(t => t.Item == item);

        void Start()
        {
            root = DMScreenScale.Attach(GetComponent<UIDocument>());
            root.pickingMode = PickingMode.Ignore;
            // Never in the way of a menu's buttons.
            root.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            taskList = root.Q("tasks");
            brokenText = root.Q<Label>("broken-text");
            weatherName = root.Q<Label>("weather");
            favorLine = new DMFavorLine(root.Q<Label>("favor"));
            placeLine = new DMPlaceLine(root.Q<Label>("place"));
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
            news = root.Q("news");
            moments = new DMHudMoments(news, root.Q("notes"));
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
            // Also after the end where no result is written (a dream started by itself, for testing).
            bool inDream = playing || (state != null && (state.RoundState == DMRoundState.Success || state.RoundState == DMRoundState.Failed));
            // Behind a pop-up the HUD stays (it is drawn below it); behind a menu screen it does not.
            bool menu = DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current != DMOutGameScreen.None;
            // The result needs the whole screen, and tells how many tasks were done.
            bool visible = inDream && !menu && !DMOutGameUI.CoversScreen && !DMResultView.IsShowing;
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
            // What happened to a caught player is written over the ball: no names of things lying around it.
            Show(tagLayer, DMViewCamera.Instance == null || DMViewCamera.Instance.FollowedBall == null);
            Show(brokenText, state.BrokenValue > 0);
            UpdateRound(state);
            UpdateEscape(state);
            UpdateTags();
            UpdateCard();
            Camera view = DMViewCamera.Instance != null ? DMViewCamera.Instance.Camera : null;
            moments.Draw(view);
            if (view != null)
            {
                placeLine.Update(view.transform.position);
            }
        }

        void UpdateRound(DMGameState state)
        {
            Show(weatherName, state.Weather != null);
            if (state.Weather != null)
            {
                weatherName.text = DMText.Of(state.Weather.displayName);
            }
            favorLine.Update();
            while (tasks.Count < state.Objectives.Count)
            {
                var row = new DMTaskRow();
                tasks.Add(row);
                taskList.Add(row);
            }
            const int many = 4;
            taskList.EnableInClassList("tasks--many", state.Objectives.Count >= many);
            for (int i = 0; i < tasks.Count; i++)
            {
                bool used = i < state.Objectives.Count;
                Show(tasks[i], used);
                if (used)
                {
                    tasks[i].Set(state.Objectives[i]);
                }
            }
            if (state.BrokenValue != shownBroken)
            {
                shownBroken = state.BrokenValue;
                brokenText.text = DMText.With($"깨뜨린 금액 {shownBroken:N0}");
            }
        }

        void UpdateEscape(DMGameState state)
        {
            DMEscapePoint point = DMEscapePoint.Instance;
            bool open = state.RoundState == DMRoundState.Playing && state.EscapeOpen && point != null && point.Settings != null;
            DMMotion.Show(escapePanel, open);
            if (open && !wasEscapeOpen)
            {
                DMHud.ShowMessage(DMText.Of(point.Settings.openedText));
                shownEscape = -1;
            }
            wasEscapeOpen = open;
            int counts = state.EscapeInside * 100 + state.EscapeNeeded;
            if (open && counts != shownEscape)
            {
                shownEscape = counts;
                escapeText.text = $"{DMText.Of(point.Settings.gatherText)}  {state.EscapeInside}/{state.EscapeNeeded}";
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
                    if (inAnyHand || item.IsPocketed || DMRescueMarks.IsMarked(item) || to.sqrMagnitude > tagDistance * tagDistance || Vector3.Dot(to, ahead) <= 0.05f
                        || IsBehindFriend(eye, at))
                    {
                        continue;
                    }
                    Vector2 onPanel = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, at, view);
                    // Under the boxes or the task list only a part of it would show.
                    if (taskList.worldBound.Contains(onPanel) || (DMHotbar.Instance != null && DMHotbar.Instance.Covers(onPanel)))
                    {
                        continue;
                    }
                    if (used == tags.Count)
                    {
                        tags.Add(new DMPriceTagView(priceTagLayout, tagLayer));
                    }
                    DMPriceTagView tag = tags[used++];
                    tag.Set(item, DMGameState.Instance.Wants(item));
                    tag.MoveTo(onPanel);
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
            // The slot of what is in the hand says all about it (DMHotbar): the card is for what the player looks at beside it.
            bool armed = item is IDMHandTool || (doll != null && doll.Pocket != null && doll.Pocket.InHand != null);
            if (doll != null && (!held || armed))
            {
                held = false;
                item = doll.Grab.TraceForValuable();
            }
            cardAnchor.EnableInClassList("card-anchor--held", held);
            cardAnchor.EnableInClassList("card-anchor--armed", armed);
            Show(card, item != null);
            if (item == null)
            {
                shownCard = 0;
                return;
            }
            bool wanted = DMGameState.Instance.Wants(item);
            var tool = item as IDMHandTool;
            // Percent of the usual speed under it.
            int pace = held ? Mathf.RoundToInt(doll.Grab.WalkScale * 100f) : 100;
            // Everything the card shows, in one number: rewritten only when one of them changes.
            int now = System.HashCode.Combine(item.GetInstanceID(), item.CurrentValue, item.Cracks, item.NumHolders, held, item.ShowsPrice, System.HashCode.Combine(item.Padding, item.IsStrapped, wanted, armed, item.IsScared ? 1f + item.Fear.Calm : 0f, held && IsOverMusicBox(item), DMLastInput.IsPad ? -pace : pace, item.Quirk));
            // The keys can be changed in the settings: looked up once a second, not every frame.
            if (now == shownCard && Time.unscaledTime - keysAt < 1f)
            {
                return;
            }
            shownCard = now;
            bool ball = item is DMCottonBall;
            cardName.text = ball ? DMText.With($"{item.DisplayName}  ·  오르골에 놓으면 다시 일어난다") : wanted ? DMText.With($"★ {item.Title}  ·  이 꿈의 할 일") : item.Title;
            bool priced = !ball && item.ShowsPrice;
            Show(cardValue, priced);
            Show(cardCracks, priced && item.MaxCracks > 0);
            if (priced)
            {
                cardValue.text = item.CurrentValue.ToString("N0");
                cardCracks.text = (item.IsScared ? DMText.With($"달램 {item.Fear.Calm * 100f:0}%  ·  ") : "") + (item.IsSturdy ? DMText.Of("깨지지 않는다") : DMText.With($"금 {item.Cracks}/{item.MaxCracks}")) + (item.Padding > 0 ? DMText.With($"  ·  포장 {item.Padding}") : "") + (item.IsStrapped ? DMText.Of("  ·  끈") : "");
                cardCracks.EnableInClassList("card-cracks--hurt", item.Cracks > 0);
            }
            // Tell players up front that one of them cannot lift it alone.
            int needed = item.PeopleNeeded(doll.Grab.MaxLiftKg);
            string heavy = needed > 1 ? DMText.With($"무거움: {needed}명 필요 (지금 {item.NumHolders}명)") : "";
            if (pace < 100)
            {
                heavy += (heavy.Length > 0 ? "  ·  " : "") + DMText.With($"걸음 {pace}%");
            }
            if (item.Quirk != null)
            {
                heavy = DMText.Of(item.Quirk.effect) + (heavy.Length > 0 ? "\n" + heavy : "");
            }
            Show(cardHeavy, heavy.Length > 0);
            cardHeavy.text = heavy;
            keysAt = Time.unscaledTime;
            bool letGo = held && IsOverMusicBox(item);
            bool fits = doll.Pocket != null && doll.Pocket.Settings.Fits(item);
            // With something in the hand the grab button is for that.
            string keys = armed ? item.IsScared && doll.Grab.HeldTool is DMPurifier ? DMText.With($"{DMControls.KeyName(DMControls.Grab)} 누르고 있기: 달래기") : fits ? StoreText : null : tool != null ? DMText.With($"{DMControls.KeyName(DMControls.Grab)}: 집기") : letGo ? LetGoText(item, ball) : held ? HeldText(doll, item, ball)
                : fits ? DMText.With($"{GrabText}  ·  {StoreText}")
                : grabs < GrabsToLearn ? GrabText : null;
            if (item.IsScared && !armed)
            {
                keys = DMText.Of("자장가 태엽통으로 달래면 정화된다. 그 전에 깨지면 겁이 터진다") + (keys != null ? "\n" + keys : "");
            }
            if (!DMSettings.Current.showKeyHints && !letGo && !item.IsScared)
            {
                keys = null;
            }
            Show(cardKeys, keys != null);
            cardKeys.text = keys ?? "";
            cardKeys.EnableInClassList("card-keys--now", letGo);
        }

        /// <summary>Held where it would count: only letting go is missing.</summary>
        static bool IsOverMusicBox(DMValuable item) =>
            item.CanExtract && DMExtractionZone.Instance != null && DMExtractionZone.Instance.Contains(item.transform.position);

        static string LetGoText(DMValuable item, bool ball)
        {
            string who = item.NumHolders > 1 ? DMText.Of("모두 손을 놓으면") : DMText.Of("손을 놓으면");
            return ball ? DMText.With($"{who} 다시 일어난다") : DMText.With($"{who} 납품된다");
        }

        static string StoreText => DMText.With($"{DMControls.KeyName(DMControls.Interact)}: 주머니에 넣기");

        static string GrabText => DMSettings.Current.grabToggle ? DMText.With($"{DMControls.KeyName(DMControls.Grab)}: 잡기")
            : DMText.With($"{DMControls.KeyName(DMControls.Grab)} 누르고 있기: 잡기");

        static string HeldText(DMDoll doll, DMValuable item, bool ball)
        {
            string text = DMText.With($"{DMControls.AlongName}: 당기기 · 밀기");
            if (DMSettings.Current.grabToggle)
            {
                text = DMText.With($"{DMControls.KeyName(DMControls.Grab)}: 놓기  ·  {text}");
            }
            if (doll.Grab.CanRotateHeld)
            {
                text += DMText.With($"  ·  {DMControls.KeyName(DMControls.Rotate)} 누르고 {DMControls.LookName}: 돌리기");
            }
            if (doll.Throw != null && doll.Throw.Throwable == item)
            {
                text += DMText.With($"  ·  {DMControls.KeyName(DMControls.Throw)}: 던지기");
            }
            if (doll.Pocket != null && doll.Pocket.Settings.Fits(item))
            {
                text += $"  ·  {StoreText}";
            }
            // Until the first delivery: where it goes.
            return !ball && item.CanExtract && !DMHudMoments.SawDelivery ? DMText.With($"현관 홀의 오르골 위에 놓으면 납품\n{text}") : text;
        }
    }
}
