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
        /// <summary>At the wardrobe between dreams: clothes, color, hat and name (<see cref="DMOutfitView"/>).</summary>
        Outfit,
        /// <summary>The camera flies for a picture (<see cref="DMPhotoView"/>).</summary>
        Photo
    }
}
