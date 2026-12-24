namespace DreamMovers
{
    /// <summary>
    /// Anything held in the hand that has something to show: it only gives numbers, <see cref="DMToolHud"/> draws them the way
    /// its <see cref="DMToolHudData"/> says. Shown while it is in this player's hand, gone when it is put down.
    /// </summary>
    public interface IDMToolHudSource
    {
        string DisplayName { get; }
        DMToolHudData HudData { get; }
        /// <summary>As it is this frame.</summary>
        DMToolHudState HudState { get; }
    }
}
