namespace DreamMovers
{
    /// <summary>What becomes of a piece of equipment once it was used in a dream. Saved in assets: never renumber.</summary>
    public enum DMEquipmentUse
    {
        /// <summary>Worn or switched, as often as wanted.</summary>
        Stays = 0,
        /// <summary>Once per dream; it comes back to the shelf afterwards.</summary>
        OncePerDream = 1,
        /// <summary>Gone for good.</summary>
        UsedUp = 2,
    }
}
