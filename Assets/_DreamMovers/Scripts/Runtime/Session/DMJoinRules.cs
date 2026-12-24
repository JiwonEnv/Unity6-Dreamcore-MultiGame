namespace DreamMovers
{
    /// <summary>The host's rule for who may come in. What they are told is in <see cref="DMConnectionMessages"/>.</summary>
    public static class DMJoinRules
    {
        /// <summary>The host's rule for a knocking player. Empty reason when let in.</summary>
        public static bool Evaluate(DMJoinRequest request, string hostVersion, int playersInRoom, int maxPlayers, bool roundRunning, bool allowDuringRound, out string reason)
        {
            if (string.IsNullOrEmpty(request.Version) || request.Version != hostVersion)
            {
                reason = DMConnectionMessages.OtherVersion(hostVersion, request.Version);
                return false;
            }
            if (playersInRoom >= maxPlayers)
            {
                reason = DMConnectionMessages.RoomFull(maxPlayers);
                return false;
            }
            if (roundRunning && !allowDuringRound)
            {
                reason = DMConnectionMessages.RoundRunning;
                return false;
            }
            reason = string.Empty;
            return true;
        }
    }
}
