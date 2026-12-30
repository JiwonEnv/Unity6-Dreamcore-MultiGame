namespace DreamMovers
{
    /// <summary>What becomes of a piece of equipment once it was used in a dream. Saved in assets: never renumber.</summary>
    public enum DMEquipmentUse
    {
        /// <summary>On the body, worn or switched as often as wanted.</summary>
        Stays = 0,
        /// <summary>Gone for good.</summary>
        UsedUp = 2,
        /// <summary>Taken out once per dream, and then a real thing in it (<see cref="DMTakeHome"/>).</summary>
        TakenHome = 3,
    }
}
