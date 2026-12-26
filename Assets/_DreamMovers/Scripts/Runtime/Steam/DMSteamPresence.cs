using Steamworks;

namespace DreamMovers
{
    /// <summary>
    /// What friends see under this player's name in Steam (rich presence): where they are and who they play with.
    /// "status" shows in Steam's game info for any app; the line in the friends list itself also needs the texts set up
    /// on Steamworks under the game's own App ID.
    /// </summary>
    public static class DMSteamPresence
    {
        const float CheckSeconds = 2f;

        static float nextCheck;
        static string shownStatus;
        static string shownGroup;
        static int shownSize;

        /// <summary>Every frame while Steam runs; writes only what changed.</summary>
        internal static void Tick(float now)
        {
            if (now < nextCheck && nextCheck - now <= CheckSeconds)
            {
                return;
            }
            nextCheck = now + CheckSeconds;
            string status = Describe();
            if (status != shownStatus)
            {
                shownStatus = status;
                SteamFriends.SetRichPresence("status", status);
            }
            string group = DMSteamLobby.Current.HasValue ? DMSteamLobby.Current.Value.Id.Value.ToString() : string.Empty;
            int size = DMSteamLobby.Current.HasValue ? DMSteamLobby.Current.Value.MemberCount : 0;
            if (group != shownGroup || size != shownSize)
            {
                shownGroup = group;
                shownSize = size;
                SteamFriends.SetRichPresence("steam_player_group", group);
                SteamFriends.SetRichPresence("steam_player_group_size", size > 0 ? size.ToString() : string.Empty);
            }
        }

        static string Describe()
        {
            if (!DMSession.InRoom)
            {
                return DMSteamLobby.IsWaitingForRoom ? DMText.Of("친구를 기다리는 중") : DMText.Of("메뉴");
            }
            DMGameState state = DMGameState.Instance;
            bool dreaming = state != null && state.RoundState == DMRoundState.Playing;
            string place = dreaming ? DMText.Of("꿈속에서 수거 중") : DMText.Of("대기실");
            return DMSession.IsSolo || state == null ? place : $"{place} ({state.Players.Count}/{DMSession.MaxPlayers})";
        }
    }
}
