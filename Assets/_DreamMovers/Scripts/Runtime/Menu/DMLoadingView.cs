using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The loading screen (UI_Loading.uxml): shows itself while something is being waited for, says what, and shows
    /// a tip (<see cref="DMLoadingTips"/>) while a place is being loaded.
    /// </summary>
    public class DMLoadingView
    {
        /// <summary>How long (s) the light takes along the thread once.</summary>
        const float SweepSeconds = 1.6f;
        /// <summary>How long (s) one tip stays when it takes longer.</summary>
        const float TipSeconds = 7f;

        readonly DMLoadingTips tips = new DMLoadingTips();
        float tipUntil;
        VisualElement root;
        Label title;
        Label small;
        Button cancel;
        VisualElement tipBox;
        Label tipText;
        VisualElement light;
        DMLoadingQuest quest;

        public bool Visible { get; private set; }

        public void Bind(VisualElement holder)
        {
            root = holder;
            title = root?.Q<Label>("loading-text");
            small = root?.Q<Label>("loading-detail");
            cancel = root?.Q<Button>("cancel");
            if (cancel != null)
            {
                cancel.clicked += () => DMSession.Leave();
            }
            tipBox = root?.Q("loading-tip");
            tipText = root?.Q<Label>("loading-tip-text");
            light = root?.Q("loading-light");
            quest = new DMLoadingQuest(root);
            DMScreenKit.SetVisible(root, false);
        }

        /// <summary>Every frame: whether to show, and what is being waited for.</summary>
        public void Tick()
        {
            string text = null;
            string detail = null;
            bool canCancel = false;
            bool withTip = false;
            bool toDream = false;
            DMGameState state = DMGameState.Instance;
            if (DMSession.IsClosing)
            {
                text = DMText.Of("방을 닫는 중…");
                detail = DMText.Of("다른 사람에게 알리는 중");
            }
            else if (DMSession.IsLoadingScene)
            {
                text = DMSession.IsLoadingWorkshop ? DMText.Of("공방으로 가는 중…") : DMText.Of("불러오는 중…");
                withTip = DMSession.IsLoadingWorkshop;
            }
            else if (DMSteamLobby.IsJoining)
            {
                text = DMText.Of("친구의 방을 찾는 중…");
                detail = "Steam";
            }
            else if (DMSteamLobby.IsWaitingForRoom)
            {
                // Accepted an invite while the friends were in a dream: in the Steam lobby, not in the room yet.
                text = DMText.Of("친구들이 꿈에서 돌아오기를 기다리는 중…");
                detail = DMText.Of("판이 끝나고 모두 돌아오면 자동으로 들어갑니다");
                canCancel = true;
            }
            else if (DMRoomFlow.IsChangingScene)
            {
                text = DMRoomFlow.GoingToDream ? DMText.Of("꿈에 들어가는 중…") : DMRoomFlow.GoingToWorkshop ? DMText.Of("공방으로 가는 중…") : DMText.Of("대기실로 돌아가는 중…");
                withTip = true;
                toDream = DMRoomFlow.GoingToDream;
            }
            else if (DMSession.IsConnecting)
            {
                text = DMText.Of("접속하는 중…");
                detail = DMText.With($"{DMSession.HostLabel} · {Mathf.FloorToInt(DMSession.ConnectingSeconds)}초");
                canCancel = true;
            }
            else if (DMSession.IsListening && WaitingForMap(state != null ? state.RoundState : (DMRoundState?)null, DMLevelSync.Ready, DMLevelSync.Failed))
            {
                // Preparing on the host, or this machine still building the map (joined mid-round, slow PC).
                text = DMText.Of("꿈을 짓는 중…");
                withTip = true;
                toDream = true;
                canCancel = true;
            }
            bool show = text != null;
            if (show && withTip && (!Visible || Time.unscaledTime > tipUntil))
            {
                tips.Next();
                tipUntil = Time.unscaledTime + TipSeconds;
            }
            Visible = show && root != null;
            if (!Visible)
            {
                DMMotion.Show(root, false);
            }
            else
            {
                // At once: what goes on behind it is not to be seen.
                DMMotion.Hide(root);
                DMScreenKit.SetVisible(root, true);
                title.text = text;
                small.text = detail ?? string.Empty;
                DMScreenKit.SetVisible(small, detail != null);
                tipText.text = tips.Current;
                DMScreenKit.SetVisible(tipBox, withTip);
                quest.Show(toDream);
                Sweep();
                DMScreenKit.SetVisible(cancel, canCancel);
            }
        }

        /// <summary>The light runs along the thread: still going. Without movement it fills the thread and stands.</summary>
        void Sweep()
        {
            const float width = 30f;
            bool still = DMSettings.Current.reduceMotion;
            float along = Mathf.Repeat(Time.unscaledTime / SweepSeconds, 1f);
            light.style.width = Length.Percent(still ? 100f : width);
            light.style.left = Length.Percent(still ? 0f : Mathf.Lerp(-width, 100f, along));
        }

        /// <summary>
        /// The loading screen covers the game while the round is being prepared or this machine is still building the
        /// map. Never for an aborted round (the HUD says why) or a build that already failed (the player is sent back).
        /// </summary>
        public static bool WaitingForMap(DMRoundState? round, bool mapReady, bool mapFailed)
        {
            if (round == null)
            {
                return true;
            }
            if (round == DMRoundState.Aborted || mapFailed)
            {
                return false;
            }
            return round == DMRoundState.Preparing || !mapReady;
        }
    }
}
