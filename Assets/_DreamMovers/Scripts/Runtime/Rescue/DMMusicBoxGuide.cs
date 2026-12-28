namespace DreamMovers
{
    /// <summary>
    /// When the music box gets a mark, and what stands on it: carrying a caught friend, carrying an antique before the first
    /// delivery, and for a moment when the way out opens. Drawn by <see cref="DMRescueMarks"/>.
    /// </summary>
    public class DMMusicBoxGuide
    {
        float? openedAt;

        /// <summary>The words beside the name of the music box (may be empty), or null: no mark now.</summary>
        /// <param name="toDeliver">An antique that can be delivered hangs on the thread.</param>
        /// <param name="knowsDelivery">This player has seen a delivery.</param>
        public string Note(bool friendInHand, bool toDeliver, bool knowsDelivery, bool wayOutOpen, float now, DMRescueSettings settings)
        {
            openedAt = wayOutOpen ? openedAt ?? now : null;
            if (friendInHand && settings.showMusicBox)
            {
                return string.Empty;
            }
            if (openedAt.HasValue && now - openedAt.Value < settings.wayOutSeconds)
            {
                return DMText.Of("나가는 곳");
            }
            return toDeliver && !knowsDelivery && settings.showUntilFirstDelivery ? DMText.Of("납품하는 곳") : null;
        }
    }
}
