using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// What the pop-ups say and what a yes does, all in one place. Why a room was refused or closed is said by
    /// <see cref="DMConnectionMessages"/> and comes in here through <see cref="DMSession.MenuMessage"/>.
    /// </summary>
    public static class DMRoomQuestions
    {
        /// <summary>Back in the menu with something to say (left, refused, connection lost): say it once.</summary>
        public static void TellMenuMessage(DMPopup popup)
        {
            if (string.IsNullOrEmpty(DMSession.MenuMessage))
            {
                return;
            }
            if (DMJoinRetry.Offers(DMSession.MenuMessage))
            {
                popup.Show("친구의 방", DMSession.MenuMessage, "다시 시도", DMJoinRetry.Go, "닫기");
            }
            else
            {
                popup.Show("알림", DMSession.MenuMessage, "확인", null);
            }
            DMSession.MenuMessage = null;
        }

        /// <summary>A save that could not be read or written.</summary>
        public static void TellAboutFiles(DMPopup popup)
        {
            if (DMSafeFile.TakeNotice(out string notice))
            {
                popup.Show("저장 파일", notice, "확인", null);
            }
        }

        /// <summary>Playing with friends goes through Steam: say so when it is not running.</summary>
        public static bool NeedSteam(DMPopup popup)
        {
            if (DMSteam.TryStart())
            {
                return true;
            }
            popup.Show("Steam 필요", $"{DMSteam.LastError}. 친구와 하려면 Steam을 켜고 로그인해 주세요. 혼자 하기는 Steam 없이 할 수 있습니다.", "확인", null);
            return false;
        }

        /// <summary>Steam asked to join a friend while this machine is in a room: leave it first, if the player agrees.</summary>
        public static void AskLeaveForFriend(DMPopup popup)
        {
            NetworkManager net = NetworkManager.Singleton;
            bool hostWithPlayers = net != null && net.IsServer && net.ConnectedClientsIds.Count > 1;
            string message = hostWithPlayers
                ? "친구의 방에 참가하려면 지금 방을 닫아야 합니다. 다른 사람도 모두 메뉴로 돌아갑니다. 참가할까요?"
                : "지금 게임을 나가고 친구의 방에 참가할까요?";
            popup.Show("친구 방 참가", message, "참가", DMSteamLobby.AcceptAskedJoin, "취소", DMSteamLobby.CancelAskedJoin);
        }

        public static void AskKick(DMPopup popup, ulong clientId, string name)
        {
            popup.Show("내보내기", $"{name} 님을 방에서 내보낼까요? 이 방에는 다시 들어올 수 없습니다.", "내보내기", () => DMDoorkeeper.Kick(clientId), "취소");
        }

        public static void AskLeave(DMPopup popup)
        {
            NetworkManager net = NetworkManager.Singleton;
            bool host = net != null && net.IsServer;
            string message = host ? "방을 닫을까요? 다른 사람도 모두 메뉴로 돌아갑니다." : "방을 나갈까요?";
            popup.Show("방 나가기", message, "나가기", () => DMSession.Leave(), "취소");
        }

        public static void AskQuit(DMPopup popup)
        {
            popup.Show("종료", "게임을 끌까요?", "끄기", Quit, "취소");
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
