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
                popup.Show(DMText.Of("친구의 방"), DMText.Of(DMSession.MenuMessage), DMText.Of("다시 시도"), DMJoinRetry.Go, DMText.Of("닫기"));
            }
            else
            {
                popup.Show(DMText.Of("알림"), DMText.Of(DMSession.MenuMessage), DMText.Of("확인"), null);
            }
            DMSession.MenuMessage = null;
        }

        /// <summary>A save that could not be read or written.</summary>
        public static void TellAboutFiles(DMPopup popup)
        {
            if (DMSafeFile.TakeNotice(out string notice))
            {
                popup.Show(DMText.Of("저장 파일"), DMText.Of(notice), DMText.Of("확인"), null);
            }
        }

        /// <summary>Playing with friends goes through Steam: say so when it is not running.</summary>
        public static bool NeedSteam(DMPopup popup)
        {
            if (DMSteam.TryStart())
            {
                return true;
            }
            popup.Show(DMText.Of("Steam 필요"), DMText.With($"{DMSteam.LastError}. 친구와 하려면 Steam을 켜고 로그인해 주세요. 혼자 하기는 Steam 없이 할 수 있습니다."), DMText.Of("확인"), null);
            return false;
        }

        /// <summary>Steam asked to join a friend while this machine is in a room: leave it first, if the player agrees.</summary>
        public static void AskLeaveForFriend(DMPopup popup)
        {
            NetworkManager net = NetworkManager.Singleton;
            bool hostWithPlayers = net != null && net.IsServer && net.ConnectedClientsIds.Count > 1;
            string message = hostWithPlayers
                ? DMText.Of("친구의 방에 참가하려면 지금 방을 닫아야 합니다. 다른 사람도 모두 메뉴로 돌아갑니다. 참가할까요?")
                : DMText.Of("지금 게임을 나가고 친구의 방에 참가할까요?");
            popup.Show(DMText.Of("친구 방 참가"), message, DMText.Of("참가"), DMSteamLobby.AcceptAskedJoin, DMText.Of("취소"), DMSteamLobby.CancelAskedJoin);
        }

        public static void AskKick(DMPopup popup, ulong clientId, string name)
        {
            popup.Show(DMText.Of("내보내기"), DMText.With($"{name} 님을 방에서 내보낼까요? 이 방에는 다시 들어올 수 없습니다."), DMText.Of("내보내기"), () => DMDoorkeeper.Kick(clientId), DMText.Of("취소"));
        }

        public static void AskLeave(DMPopup popup)
        {
            NetworkManager net = NetworkManager.Singleton;
            bool host = net != null && net.IsServer;
            string message = host ? DMText.Of("방을 닫을까요? 다른 사람도 모두 메뉴로 돌아갑니다.") : DMText.Of("방을 나갈까요?");
            popup.Show(DMText.Of("방 나가기"), message, DMText.Of("나가기"), () => DMSession.Leave(), DMText.Of("취소"));
        }

        public static void AskQuit(DMPopup popup)
        {
            popup.Show(DMText.Of("종료"), DMText.Of("게임을 끌까요?"), DMText.Of("끄기"), Quit, DMText.Of("취소"));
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
