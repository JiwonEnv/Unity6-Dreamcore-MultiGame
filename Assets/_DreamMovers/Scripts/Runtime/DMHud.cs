using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Prototype HUD drawn with IMGUI: crosshair, caught and hiding prompts, how the round stands; monster cues are
    /// <see cref="DMMonsterCues"/>, the waiting room and the workshop <see cref="DMRoomPrompts"/>.
    /// Antique tags, tasks and the stir warning are in UI Toolkit now (<see cref="DMHudView"/>); this draws them only in a
    /// scene without that view.
    /// It also drives the dream collapse value (global shader float _DreamCollapse) the oil pastel shader will read:
    /// full color until stability falls to half, then fading toward a bare sketch. Ported from the UE5 ADMHUD.
    /// </summary>
    public class DMHud : MonoBehaviour
    {
        static readonly int CollapseId = Shader.PropertyToID("_DreamCollapse");

        static Font koreanFont;
        static string message;
        static float messageUntil;

        [Tooltip("Price tags are drawn on items closer than this (m).")]
        [SerializeField] float tagDistance = 7f;
        [Tooltip("The bell horse's jingle is \"heard\" (shown) within this distance (m) while it moves.")]
        [SerializeField] float jingleDistance = 25f;
        [Tooltip("Dream stability left when the picture starts losing its color.")]
        [SerializeField, Range(0f, 1f)] float collapseStartsAt = 0.5f;
        [Tooltip("How far the picture fades toward a bare sketch when stability reaches zero (1 = sketch only).")]
        [SerializeField, Range(0f, 1f)] float collapseAtWake = 0.75f;

        readonly DMHudPen pen = new DMHudPen();
        DMMonsterCues monsterCues;
        DMRoomPrompts roomPrompts;
        float collapse;

        public static DMHud Instance { get; private set; }

        /// <summary>Current value given to the oil pastel shader.</summary>
        public float Collapse => collapse;

        /// <summary>Dynamic OS font with Hangul (the built-in GUI font has none on some machines).</summary>
        public static Font KoreanFont
        {
            get
            {
                if (koreanFont == null)
                {
                    koreanFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 16);
                }
                return koreanFont;
            }
        }

        /// <summary>A short line under the crosshair for a few seconds (server messages to this player).</summary>
        public static void ShowMessage(string text)
        {
            message = text;
            messageUntil = Time.time + 3f;
        }

        void Awake()
        {
            Instance = this;
            monsterCues = new DMMonsterCues(pen, jingleDistance);
            roomPrompts = new DMRoomPrompts(pen);
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            Shader.SetGlobalFloat(CollapseId, 0f);
        }

        void Update()
        {
            UpdateDreamCollapse(Time.deltaTime);
        }

        void UpdateDreamCollapse(float deltaTime)
        {
            DMGameState state = DMGameState.Instance;
            float target = 0f;
            if (state != null)
            {
                switch (state.RoundState)
                {
                    case DMRoundState.Playing:
                        // Full color until stability drops to Collapse Starts At, then fade toward the sketch.
                        bool fades = DMDreamStir.Instance != null && DMDreamStir.Instance.FadesColor;
                        target = fades ? Mathf.Lerp(0f, collapseAtWake, Mathf.InverseLerp(collapseStartsAt, 0f, state.Stability)) : 0f;
                        break;
                    case DMRoundState.Failed:
                        target = 1f; // the dream is lost: only the sketch is left
                        break;
                }
            }
            // Same easing as UE FInterpTo at speed 1.5.
            collapse = Mathf.Lerp(collapse, target, Mathf.Clamp01(deltaTime * 1.5f));
            // The player may tone the fade down (accessibility); Collapse itself keeps the designed value.
            Shader.SetGlobalFloat(CollapseId, collapse * DMSettings.Current.collapseIntensity);
        }

        /// <summary>Tests: jump straight to the current target instead of easing.</summary>
        public void SnapCollapse()
        {
            UpdateDreamCollapse(1f);
        }

        void OnGUI()
        {
            NetworkManager manager = NetworkManager.Singleton;
            if (manager == null || !manager.IsListening || Event.current.type != EventType.Repaint || DMOutGameUI.CoversScreen)
            {
                return;
            }
            pen.Prepare();
            Camera view = DMViewCamera.Instance != null ? DMViewCamera.Instance.Camera : Camera.main;
            if (view == null)
            {
                return;
            }
            if (DMOutGameUI.BlocksGameInput)
            {
                // IMGUI draws over UI Toolkit: nothing over a menu screen; over a pop-up during play only the top strip
                // (score and timer, or the waiting room's title), which the centred pop-up does not reach.
                if (DMOutGameUI.Instance.Current == DMOutGameScreen.None)
                {
                    DrawRoundInfo(true);
                }
                return;
            }
            if (!DMHudView.IsShowing)
            {
                DrawPriceTags(view);
            }
            monsterCues.Draw(view);
            DrawCrosshairAndTarget();
            DrawDownedMessage();
            DrawHidingPrompt();
            DrawRoundInfo();
            if (Time.time < messageUntil)
            {
                pen.Text(message, new Vector2(Screen.width * 0.5f, Screen.height * 0.7f), DMHudPen.Warning, 16);
            }
        }

        /// <param name="topOnly">Only the top strip (a pop-up is up in the middle of the screen).</param>
        void DrawRoundInfo(bool topOnly = false)
        {
            DMGameState state = DMGameState.Instance;
            if (state == null)
            {
                return;
            }
            if (state.RoundState == DMRoundState.Waiting)
            {
                roomPrompts.Draw(state, topOnly);
                return;
            }
            float centerX = Screen.width * 0.5f;
            if (!DMHudView.IsShowing)
            {
                DrawTasksAndTimer(state, centerX);
            }
            if (topOnly)
            {
                return;
            }

            float y = Screen.height * 0.4f;
            switch (state.RoundState)
            {
                case DMRoundState.Preparing:
                    pen.Text("꿈을 준비하는 중...", new Vector2(centerX, y), DMHudPen.Paper, 28);
                    break;
                case DMRoundState.Aborted:
                    pen.Text("꿈을 만들지 못했습니다", new Vector2(centerX, y), DMHudPen.Warning, 36);
                    pen.Text(GoingBack, new Vector2(centerX, y + 44f), DMHudPen.Paper, 18);
                    break;
                case DMRoundState.Success:
                case DMRoundState.Failed:
                    if (DMResultView.IsShowing)
                    {
                        break;
                    }
                    bool won = state.RoundState == DMRoundState.Success;
                    pen.Text(won ? "수거 성공!" : "수거 실패...", new Vector2(centerX, y), won ? DMHudPen.Good : DMHudPen.Warning, 48);
                    pen.Text(GoingBack, new Vector2(centerX, y + 50f), DMHudPen.Paper, 18);
                    break;
            }
        }

        /// <summary>Where everyone goes after the dream (<see cref="DMRoomFlow.LeaveDream"/>).</summary>
        static string GoingBack => DMWorkshop.Instance != null && DMWorkshop.Instance.IsOpen ? "잠시 후 공방으로 돌아갑니다" : "잠시 후 대기실로 돌아갑니다";

        void DrawTasksAndTimer(DMGameState state, float centerX)
        {
            // One line per task, then stability below them if the dream has a time limit.
            float lineY = 40f;
            for (int i = 0; i < state.Objectives.Count; i++)
            {
                DMObjectiveProgress objective = state.Objectives[i];
                pen.Text(objective.Label, new Vector2(centerX, lineY), objective.IsComplete ? DMHudPen.Good : DMHudPen.Paper, 22);
                lineY += 32f;
            }
            if (state.Objectives.Count == 0)
            {
                lineY += 32f;
            }
            if (state.HasTimeLimit)
            {
                int seconds = Mathf.CeilToInt(state.RemainingSeconds);
                pen.Text($"꿈 안정도 {Mathf.CeilToInt(state.Stability * 100f)}%  ·  깨기까지 {seconds / 60}:{seconds % 60:00}", new Vector2(centerX, lineY), seconds <= 60 ? DMHudPen.Warning : DMHudPen.Paper, 18);
                lineY += 28f;
            }
            if (state.BrokenValue > 0)
            {
                pen.Text($"깨뜨린 금액 {state.BrokenValue:N0}", new Vector2(centerX, lineY), DMHudPen.Warning, 14);
            }
        }

        void DrawPriceTags(Camera view)
        {
            Vector3 eye = view.transform.position;
            foreach (DMValuable valuable in DMValuable.All)
            {
                Vector3 tag = valuable.transform.position + Vector3.up * (valuable.Size.magnitude * 0.5f + 0.2f);
                if ((tag - eye).sqrMagnitude > tagDistance * tagDistance || !DMHudPen.Project(view, tag, out Vector2 at))
                {
                    continue;
                }
                if (valuable is DMCottonBall || !valuable.ShowsPrice)
                {
                    pen.Text(valuable.DisplayName, at, DMHudPen.Good, 14);
                    continue;
                }
                pen.Text(valuable.CurrentValue.ToString("N0"), at, valuable.Cracks > 0 ? DMHudPen.Warning : DMHudPen.Paper, 14);
            }
        }

        void DrawCrosshairAndTarget()
        {
            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            DMDoll doll = DMDoll.Local;
            if (doll == null)
            {
                return;
            }
            pen.Text("·", center, DMHudPen.Paper, 20);
            if (DMHudView.IsShowing)
            {
                return;
            }
            DMGrab grab = doll.Grab;
            DMValuable valuable = grab.HeldValuable;
            if (valuable == null)
            {
                valuable = grab.TraceForValuable();
            }
            if (valuable == null)
            {
                return;
            }
            if (valuable is DMCottonBall)
            {
                pen.Text($"{valuable.DisplayName}  ·  탈출 지점에 놓으면 부활", center + new Vector2(0f, 40f), DMHudPen.Good, 16);
                return;
            }
            if (!valuable.ShowsPrice)
            {
                pen.Text(valuable.DisplayName, center + new Vector2(0f, 40f), DMHudPen.Paper, 16);
                return;
            }
            pen.Text($"{valuable.DisplayName}  ·  {valuable.CurrentValue:N0}  ·  " + (valuable.IsSturdy ? "깨지지 않는다" : $"금 {valuable.Cracks}/{valuable.MaxCracks}"), center + new Vector2(0f, 40f), DMHudPen.Paper, 16);
            // Tell players up front that one of them cannot lift it alone.
            int needed = valuable.PeopleNeeded(grab.MaxLiftKg);
            if (needed > 1)
            {
                pen.Text($"무거움: {needed}명 필요 (지금 {valuable.NumHolders}명)", center + new Vector2(0f, 64f), DMHudPen.Warning, 14);
            }
        }

        void DrawDownedMessage()
        {
            if (DMDoll.Local != null || DMViewCamera.Instance == null || DMViewCamera.Instance.FollowedBall == null)
            {
                return;
            }
            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.3f);
            pen.Text("솜이 터져버렸다!", center, DMHudPen.Warning, 36);
            pen.Text("동료가 솜뭉치를 탈출 지점에 놓아주면 다시 일어납니다", center + new Vector2(0f, 44f), DMHudPen.Paper, 16);
        }

        void DrawHidingPrompt()
        {
            DMDoll doll = DMDoll.Local;
            if (doll == null)
            {
                return;
            }
            Vector2 position = new Vector2(Screen.width * 0.5f, Screen.height * 0.62f);
            if (doll.IsHiding)
            {
                pen.Text($"서랍장 안에 숨어 있다  ·  {DMHudPen.InteractKey}: 나오기", position, DMHudPen.Paper, 18);
                return;
            }
            DMHidingSpot spot = DMHidingSpot.FindReachable(doll);
            if (spot == null)
            {
                return;
            }
            if (doll.Grab.HeldValuable != null)
            {
                pen.Text(doll.Grab.HeldTool != null ? $"{DMHudPen.InteractKey}: 손에 든 것 내려놓기 (그래야 숨을 수 있다)" : "물건을 놓아야 숨을 수 있다", position, DMHudPen.Warning, 16);
            }
            else if (!spot.HasRoom)
            {
                pen.Text("서랍장이 꽉 찼다", position, DMHudPen.Warning, 16);
            }
            else
            {
                pen.Text($"{DMHudPen.InteractKey}: 서랍장에 숨기 ({spot.NumOccupants}/{spot.Capacity})", position, DMHudPen.Paper, 18);
            }
        }
    }
}
