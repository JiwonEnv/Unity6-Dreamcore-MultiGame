using System;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Everything a player is told about getting into a room or falling out of one, in one place. The menu shows it as
    /// a pop-up (<see cref="DMRoomQuestions"/>). Some of these travel from the host to the player as the reason for a
    /// disconnect, and that player's game compares them: they stay Korean here (DMText.Key, DMText.Pack), the same for host and guest, and are
    /// turned into the player's language when the pop-up shows them.
    /// </summary>
    public static class DMConnectionMessages
    {
        // ---- From the host to a guest ----

        public static readonly string HostClosedRoom = DMText.Key("방장이 방을 닫았습니다");
        /// <summary>The host's refusal while a dream runs (a Steam player who hears it goes back to waiting in the lobby).</summary>
        public static readonly string RoundRunning = DMText.Key("판이 진행 중이라 지금은 들어갈 수 없습니다. 판이 끝나고 대기실로 돌아오면 다시 참가해 주세요");
        public static readonly string Kicked = DMText.Key("방장이 방에서 내보냈습니다");
        public static readonly string RoomClosing = DMText.Key("방이 닫히는 중입니다");
        public static readonly string SteamAccountUnknown = DMText.Key("Steam 계정을 확인하지 못했습니다. 다시 참가해 주세요");
        public static readonly string TooSlowForHost = DMText.Key("방에 들어오는 데 너무 오래 걸려 연결이 끊겼습니다. 다시 참가해 주세요");

        // ---- On this machine ----

        public static readonly string TooSlow = DMText.Key("방에 들어가는 데 너무 오래 걸려 그만두었습니다. 다시 참가해 주세요");
        public static readonly string MapFailed = DMText.Key("이 PC에서 꿈(맵)을 만들지 못했습니다. 다시 참가해 주세요");
        public static readonly string NoNetworkInScene = DMText.Key("이 씬에는 네트워크가 없습니다");
        public static readonly string NeedsHostSteamId = DMText.Key("-dmsteam과 함께 쓰는 -dmclient에는 방장의 Steam ID(숫자)를 넣어 주세요");
        static readonly string HostLost = DMText.Key("방장과 연결이 끊겼습니다");

        // ---- Steam ----

        public static readonly string FriendRoomFull = DMText.Key("친구의 방이 가득 찼습니다");
        public static readonly string FriendRoomNotOpen = DMText.Key("친구의 방에 들어가지 못했습니다. 방이 닫혔거나 판이 진행 중일 수 있습니다");
        public static readonly string FriendRoomFailed = DMText.Key("친구의 방에 들어가지 못했습니다");
        public static readonly string SameSteamAccount = DMText.Key("같은 Steam 계정의 방에는 참가할 수 없습니다. 다른 계정으로 접속해 주세요");
        public static readonly string LobbyFailed = DMText.Key("Steam 로비를 만들지 못했습니다. Steam 연결을 확인해 주세요");

        static readonly string OtherVersionStart = DMText.Key("게임 버전이 다릅니다");

        public static string RoomFull(int maxPlayers) => DMText.Pack($"방이 가득 찼습니다 (최대 {maxPlayers}명)");

        public static string OtherVersion(string room, string mine) => DMText.Pack($"게임 버전이 다릅니다 (방: {VersionText(room)}, 나: {VersionText(mine)})");

        static string VersionText(string version) => string.IsNullOrEmpty(version) ? DMText.Key("알 수 없음") : version;

        /// <summary>The network would not even start.</summary>
        public static string CouldNotStart(bool host, bool overSteam, int port)
        {
            if (overSteam)
            {
                return host ? DMText.Key("Steam으로 방을 만들지 못했습니다") : DMText.Key("Steam으로 접속을 시작하지 못했습니다");
            }
            return host ? DMText.Pack($"방을 만들지 못했습니다. 포트 {port}을 다른 프로그램이 쓰고 있는지 확인해 주세요") : DMText.Key("접속을 시작하지 못했습니다. 주소를 확인해 주세요");
        }

        public static string NetworkError(bool host) => host ? DMText.Key("네트워크 오류로 방이 닫혔습니다") : DMText.Key("네트워크 오류로 연결이 끊겼습니다");

        /// <summary>
        /// What a dropped client is told. The host's own reasons are Korean and shown as they are; Netcode's English ones
        /// ("[Disconnect Event]...", "Disconnected due to host shutting down.") go to the log and become plain words.
        /// </summary>
        public static string ReasonForPlayer(string reason, bool wasConnected, string address)
        {
            if (!string.IsNullOrEmpty(reason) && IsKorean(reason))
            {
                return reason;
            }
            if (!string.IsNullOrEmpty(reason))
            {
                Debug.Log($"[DreamMovers] disconnected: {reason}");
                if (reason.IndexOf("shutting down", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return HostClosedRoom;
                }
            }
            if (wasConnected)
            {
                return HostLost;
            }
            // No address over Steam: the player joined a friend, not a typed address.
            return string.IsNullOrEmpty(address)
                ? DMText.Key("방장에게 접속하지 못했습니다. 방장이 방을 열어 두었는지 확인해 주세요")
                : DMText.Pack($"{address}에 접속하지 못했습니다. 주소와 방장 상태를 확인해 주세요");
        }

        /// <summary>The host ended it (closed the room, sent the player away): its reasons are Korean, or Netcode's shutdown text.</summary>
        public static bool HostSaidGoodbye(string reason) => !string.IsNullOrEmpty(reason)
            && (IsKorean(reason) || reason.IndexOf("shutting down", StringComparison.OrdinalIgnoreCase) >= 0);

        /// <summary>Asking for the same room again would not help: it is gone, or this player cannot get in.</summary>
        public static bool IsFinal(string message) => message == HostClosedRoom || message == RoomClosing || message == Kicked
            || message == SameSteamAccount || message == NoNetworkInScene || (message != null && message.StartsWith(OtherVersionStart, StringComparison.Ordinal));

        static bool IsKorean(string text) => text.Any(c => c >= '\uAC00' && c <= '\uD7A3');
    }
}
