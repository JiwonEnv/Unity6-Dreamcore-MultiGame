namespace DreamMovers
{
    /// <summary>What gave a caught doll away. The words for each are in <see cref="DMCaughtWords"/>.</summary>
    public enum DMCaughtWhy : byte
    {
        /// <summary>Not caught by a monster (tests).</summary>
        Unknown = 0,
        /// <summary>It had not noticed anyone; the doll was simply within reach.</summary>
        TooClose = 1,
        Seen = 2,
        SeenRunning = 3,
        SeenCarrying = 4,
        SeenInLight = 5,
        SeenHiding = 6,
        HeardSteps = 7,
        HeardLanding = 8,
        HeardBump = 9,
        HeardBreak = 10,
        HeardDoor = 11,
        HeardBell = 12,
        HeardNoise = 13,
    }
}
