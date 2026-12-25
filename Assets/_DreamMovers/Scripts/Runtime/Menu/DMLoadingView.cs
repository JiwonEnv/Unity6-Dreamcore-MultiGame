using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The loading screen (UI_Loading.uxml): shows itself while something is being waited for, says what, and shows the
    /// next tip each time it comes up.
    /// </summary>
    public class DMLoadingView
    {
        static readonly string[] Tips =
        {
            "무거운 골동품은 둘이 같이 잡아야 들립니다",
            "달리면 종 달린 말이 듣습니다",
            "촛대 집사의 촛불 빛 밖, 그림자로 다니세요",
            "골동품을 가져갈수록 꿈이 빨리 깹니다",
            "잡힌 친구는 솜뭉치가 됩니다. 오르골 침대로 데려가면 살아납니다",
            "목표를 다 채우면 오르골이 열립니다. 모두 모여야 꿈에서 나갑니다",
            "현관 홀에는 몬스터가 들어오지 못합니다",
            "잡은 물건은 돌려서 좁은 문을 지날 수 있습니다",
        };

        VisualElement root;
        Label title;
        Label small;
        Button cancel;
        int tip;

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
            DMScreenKit.SetVisible(root, false);
            tip = Random.Range(0, Tips.Length);
        }

        /// <summary>Every frame: whether to show, and what is being waited for.</summary>
        public void Tick()
        {
            string text = null;
            string detail = null;
            bool canCancel = false;
            DMGameState state = DMGameState.Instance;
            if (DMSession.IsClosing)
            {
                text = "방을 닫는 중…";
                detail = "다른 사람에게 알리는 중";
            }
            else if (DMSession.IsLoadingScene)
            {
                text = "불러오는 중…";
            }
            else if (DMSteamLobby.IsJoining)
            {
                text = "친구의 방을 찾는 중…";
                detail = "Steam";
            }
            else if (DMSteamLobby.IsWaitingForRoom)
            {
                // Accepted an invite while the friends were in a dream: in the Steam lobby, not in the room yet.
                text = "친구들이 꿈에서 돌아오기를 기다리는 중…";
                detail = "판이 끝나고 모두 돌아오면 자동으로 들어갑니다";
                canCancel = true;
            }
            else if (DMRoomFlow.IsChangingScene)
            {
                text = DMRoomFlow.GoingToDream ? "꿈에 들어가는 중…" : DMRoomFlow.GoingToWorkshop ? "공방으로 가는 중…" : "대기실로 돌아가는 중…";
                detail = Tips[tip % Tips.Length];
            }
            else if (DMSession.IsConnecting)
            {
                text = "접속하는 중…";
                detail = $"{DMSession.HostLabel} · {Mathf.FloorToInt(DMSession.ConnectingSeconds)}초";
                canCancel = true;
            }
            else if (DMSession.IsListening && WaitingForMap(state != null ? state.RoundState : (DMRoundState?)null, DMLevelSync.Ready, DMLevelSync.Failed))
            {
                // Preparing on the host, or this machine still building the map (joined mid-round, slow PC).
                text = "꿈을 짓는 중…";
                detail = Tips[tip % Tips.Length];
                canCancel = true;
            }
            bool show = text != null;
            if (show && !Visible)
            {
                tip = (tip + 1) % Tips.Length;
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
                DMScreenKit.SetVisible(cancel, canCancel);
            }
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
