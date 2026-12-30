using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The in-game HUD's UI Toolkit part: tasks and the way out at the top, a tag on every antique nearby, a
    /// card for the one in hand or aimed at (<see cref="DMItemCard"/>). Layouts are UI_Hud.uxml and UI_PriceTag.uxml,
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
        VisualElement round;
        VisualElement taskList;
        Label brokenText;
        VisualElement news;
        Label weatherName;
        DMFavorLine favorLine;
        DMPlaceLine placeLine;
        VisualElement escapePanel;
        Label escapeText;
        VisualElement tagLayer;
        DMItemCard card;

        int shownBroken = -1;
        int shownEscape = -1;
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
            round = root.Q("round");
            taskList = root.Q("tasks");
            brokenText = root.Q<Label>("broken-text");
            weatherName = root.Q<Label>("weather");
            favorLine = new DMFavorLine(root.Q<Label>("favor"));
            placeLine = new DMPlaceLine(root.Q<Label>("place"), root.Q<Label>("place-about"));
            escapePanel = root.Q("escape");
            escapeText = root.Q<Label>("escape-text");
            tagLayer = root.Q("tags");
            card = new DMItemCard(root);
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
            Show(round, !DMToolHud.FillsView);
            UpdateRound(state);
            UpdateEscape(state);
            UpdateTags();
            card.Update();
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
                brokenText.text = DMText.With($"깨뜨린 골동품 {DMWorth.Of(state.BrokenCount, shownBroken)}");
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
                // Its title and the favor as well, not only the rows.
                Rect tasksPanel = taskList.parent.worldBound;
                // The card tells everything about the one in hand, or the one looked at.
                DMValuable inHand = DMDoll.Local != null ? DMDoll.Local.Grab.HeldValuable : null;
                for (int i = 0; i < DMValuable.All.Count; i++)
                {
                    DMValuable item = DMValuable.All[i];
                    bool wanted = DMGameState.Instance.Wants(item);
                    if (DMPriceTagView.IsBlank(item, wanted))
                    {
                        continue;
                    }
                    Vector3 at = item.transform.position + Vector3.up * (item.Size.magnitude * 0.5f + 0.2f);
                    Vector3 to = at - eye;
                    // A weapon in a friend's hand needs no name either.
                    bool inAnyHand = item == inHand || (item is IDMHandTool && item.NumHolders > 0);
                    if (inAnyHand || item == card.Item || item.IsPocketed || DMRescueMarks.IsMarked(item) || to.sqrMagnitude > tagDistance * tagDistance || Vector3.Dot(to, ahead) <= 0.05f
                        || IsBehindFriend(eye, at))
                    {
                        continue;
                    }
                    Vector2 onPanel = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, at, view);
                    // Under the boxes only a part of it would show.
                    if (DMHotbar.Instance != null && DMHotbar.Instance.Covers(onPanel))
                    {
                        continue;
                    }
                    if (used == tags.Count)
                    {
                        tags.Add(new DMPriceTagView(priceTagLayout, tagLayer));
                    }
                    DMPriceTagView tag = tags[used++];
                    tag.Set(item, wanted);
                    tag.MoveTo(onPanel, tasksPanel);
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
    }
}
