namespace DreamMovers
{
    /// <summary>
    /// What a player's collection counts over all runs (<see cref="DMDreamTally"/>). Saved in assets and collections as a
    /// number: add new ones at the end.
    /// </summary>
    public enum DMTally : byte
    {
        DreamsWon,
        /// <summary>Dreams won without a single antique broken.</summary>
        DreamsUnbroken,
        /// <summary>Dreams won without anybody caught.</summary>
        DreamsUncaught,
        CarryTasks,
        CleanTasks,
        PurifyTasks,
        DefeatTasks,
        /// <summary>Special requests kept in won dreams.</summary>
        FavorsKept
    }
}
