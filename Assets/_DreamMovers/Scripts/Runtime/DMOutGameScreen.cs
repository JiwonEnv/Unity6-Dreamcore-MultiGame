namespace DreamMovers
{
    /// <summary>The out-game screen on show (None = playing, nothing over the game).</summary>
    public enum DMOutGameScreen
    {
        None,
        Title,
        Menu,
        CreateRoom,
        JoinRoom,
        Settings,
        Credits,
        Pause,
        /// <summary>In the waiting room, choosing a character (opens by itself, see <see cref="DMCharacterSelectView"/>).</summary>
        CharacterSelect,
        /// <summary>In the waiting room, at the wardrobe: clothes only (<see cref="DMOutfitView"/>).</summary>
        Outfit
    }
}
