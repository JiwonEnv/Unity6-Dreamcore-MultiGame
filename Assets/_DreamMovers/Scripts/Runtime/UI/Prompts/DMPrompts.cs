using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// What the game says for a moment while playing: the key to press here, a monster's signals, messages, the crosshair.
    /// Every line has its place in UI_Prompt.uxml; who fills which: <see cref="DMRoomPrompts"/> between dreams,
    /// <see cref="DMDreamPrompts"/> in one, <see cref="DMMonsterCues"/> for monsters. On the GameState prefab.
    /// After the camera has moved (order), so marks do not trail behind it.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(UIDocument))]
    public class DMPrompts : MonoBehaviour
    {
        const float KeyLookupSeconds = 1f;
        /// <summary>Between the lowest line and the bar under it (px).</summary>
        const float GapOverBar = 6f;

        [Tooltip("종 달린 말의 방울 소리를 화면에 알려 주는 거리(m).")]
        [SerializeField] float jingleDistance = 25f;

        readonly List<DMPromptLine> lines = new List<DMPromptLine>();
        VisualElement root;
        VisualElement crosshair;
        DMNoticeRing notice;
        VisualElement marks;
        VisualElement overBar;
        /// <summary>The panel behind the headline and what belongs to it.</summary>
        VisualElement headlineCard;
        DMRoomPrompts room;
        DMDreamPrompts dream;
        DMMonsterCues monsters;
        string interactKey;
        float interactKeyAt = -10f;
        bool interactPad;

        public static DMPrompts Instance { get; private set; }

        /// <summary>The layout's root (tests).</summary>
        public VisualElement Root => root;

        /// <summary>The words now at this place, or null.</summary>
        public string WordsAt(string place) => Line(place).Words;

        /// <summary>A message can be seen, also while it fades: what may stand in the same place waits.</summary>
        public static bool IsMessageUp => DMHud.Message != null || (Instance != null && Instance.Line("message").style.display != DisplayStyle.None);

        void OnEnable()
        {
            Instance = this;
            root = DMScreenScale.Attach(GetComponent<UIDocument>());
            root.pickingMode = PickingMode.Ignore;
            root.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            crosshair = root.Q("crosshair");
            marks = root.Q("marks");
            notice = root.Q<DMNoticeRing>();
            overBar = root.Q("over-bar");
            headlineCard = root.Q("headline-card");
            headlineCard.style.display = DisplayStyle.None;
            lines.Clear();
            root.Query<DMPromptLine>().ForEach(lines.Add);
            room = new DMRoomPrompts(this);
            dream = new DMDreamPrompts(this);
            monsters = new DMMonsterCues(this, marks, notice, jingleDistance);
        }

        void OnDisable()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public DMPromptLine Line(string place) => root.Q<DMPromptLine>(place);

        /// <summary>The place for the key to press here.</summary>
        public void SayAction(string text, DMPromptTone tone = DMPromptTone.Plain) =>
            Line("action").Say(InteractKey, text, tone, DMControls.Interact.IsPressed());

        /// <summary>The key the player bound to interact (rebindable), looked up once a second rather than every frame.</summary>
        string InteractKey
        {
            get
            {
                if (interactKey == null || interactPad != DMLastInput.IsPad || Time.unscaledTime - interactKeyAt > KeyLookupSeconds)
                {
                    interactKey = DMControls.KeyName(DMControls.Interact);
                    interactKeyAt = Time.unscaledTime;
                    interactPad = DMLastInput.IsPad;
                }
                return interactKey;
            }
        }

        void LateUpdate()
        {
            foreach (DMPromptLine line in lines)
            {
                line.Begin();
            }
            DMGameState state = DMGameState.Instance;
            NetworkManager manager = NetworkManager.Singleton;
            bool menu = DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current != DMOutGameScreen.None;
            bool visible = state != null && manager != null && manager.IsListening && !DMOutGameUI.CoversScreen && !menu && !DMStationScreens.IsAnyOpen;
            root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            // Behind a pop-up only what stands at the top: nothing to press, nothing to run from.
            bool inHand = visible && !DMOutGameUI.BlocksGameInput;
            // The wheel of emotes stands in the middle, too, and from behind the own doll does.
            bool ownEyes = DMViewCamera.Instance == null ? DMDoll.Local != null : DMViewCamera.Instance.InOwnEyes;
            crosshair.style.display = inHand && ownEyes && !DMWheel.IsOpen && !DMToolHud.FillsView ? DisplayStyle.Flex : DisplayStyle.None;
            notice.style.display = crosshair.style.display;
            marks.style.display = inHand ? DisplayStyle.Flex : DisplayStyle.None;
            if (visible)
            {
                StandOnBar();
                Fill(state, inHand);
            }
            bool headline = false;
            foreach (DMPromptLine line in lines)
            {
                line.End();
                headline |= line.IsSaid && line.parent == headlineCard;
            }
            DMMotion.Show(headlineCard, headline);
            headlineCard.EnableInClassList("prompt-card--one", !Line("headline").IsSaid);
        }

        /// <summary>The key to press stands right over the pocket bar (or, while caught, the row of friends), however tall the player's text size makes that.</summary>
        void StandOnBar()
        {
            float? bar = (DMHotbar.Instance != null ? DMHotbar.Instance.Top : null) ?? (DMSpectateBar.Instance != null ? DMSpectateBar.Instance.Top : null);
            overBar.style.bottom = bar.HasValue ? overBar.parent.worldBound.yMax - bar.Value + GapOverBar : new StyleLength(StyleKeyword.Null);
        }

        void Fill(DMGameState state, bool inHand)
        {
            if (state.RoundState == DMRoundState.Waiting)
            {
                room.Fill(state, inHand);
            }
            else if (inHand)
            {
                dream.Fill(state);
            }
            if (!inHand)
            {
                return;
            }
            Camera view = DMViewCamera.Instance != null ? DMViewCamera.Instance.Camera : Camera.main;
            if (view != null)
            {
                monsters.Fill(view);
            }
            AimCrosshair();
            // Once the dream is over, its result stands there: what was said before is of no use any more.
            bool over = state.RoundState == DMRoundState.Success || state.RoundState == DMRoundState.Failed;
            if (DMHud.Message != null && !DMWheel.IsOpen && !over)
            {
                Line("message").Say(DMHud.Message);
            }
        }

        void AimCrosshair()
        {
            DMDoll doll = DMDoll.Local;
            if (doll == null)
            {
                return;
            }
            bool held = doll.Grab.HeldValuable != null;
            bool aims = (!held || doll.Grab.HeldTool != null) && doll.Grab.TraceForValuable() != null;
            crosshair.EnableInClassList("crosshair--aim", aims);
            crosshair.EnableInClassList("crosshair--held", held && !aims && doll.Grab.HeldTool == null);
        }
    }
}
