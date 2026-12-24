using System;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The host's rule for who may come in, and what a player is told when they may not or were dropped.</summary>
    public static class DMJoinRules
    {
        public const string HostClosedRoom = "방장이 방을 닫았습니다";
        /// <summary>The host's refusal while a dream runs (a Steam player who hears it goes back to waiting in the lobby).</summary>
        public const string RoundRunningRefusal = "판이 진행 중이라 지금은 들어갈 수 없습니다. 판이 끝나고 대기실로 돌아오면 다시 참가해 주세요";
        public const string KickedReason = "방장이 방에서 내보냈습니다";

        /// <summary>The host's rule for a knocking player. Empty reason when let in.</summary>
        public static bool Evaluate(DMJoinRequest request, string hostVersion, int playersInRoom, int maxPlayers, bool roundRunning, bool allowDuringRound, out string reason)
        {
            if (string.IsNullOrEmpty(request.Version) || request.Version != hostVersion)
            {
                reason = $"게임 버전이 다릅니다 (방: {hostVersion}, 나: {(string.IsNullOrEmpty(request.Version) ? "알 수 없음" : request.Version)})";
                return false;
            }
            if (playersInRoom >= maxPlayers)
            {
                reason = $"방이 가득 찼습니다 (최대 {maxPlayers}명)";
                return false;
            }
            if (roundRunning && !allowDuringRound)
            {
                reason = RoundRunningRefusal;
                return false;
            }
            reason = string.Empty;
            return true;
        }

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
                return "방장과 연결이 끊겼습니다";
            }
            // No address over Steam: the player joined a friend, not a typed address.
            return string.IsNullOrEmpty(address)
                ? "방장에게 접속하지 못했습니다. 방장이 방을 열어 두었는지 확인해 주세요"
                : $"{address}에 접속하지 못했습니다. 주소와 방장 상태를 확인해 주세요";
        }

        /// <summary>The host ended it (closed the room, sent the player away): its reasons are Korean, or Netcode's shutdown text.</summary>
        public static bool HostSaidGoodbye(string reason) => !string.IsNullOrEmpty(reason)
            && (IsKorean(reason) || reason.IndexOf("shutting down", StringComparison.OrdinalIgnoreCase) >= 0);

        static bool IsKorean(string text) => text.Any(c => c >= '\uAC00' && c <= '\uD7A3');
    }
}
