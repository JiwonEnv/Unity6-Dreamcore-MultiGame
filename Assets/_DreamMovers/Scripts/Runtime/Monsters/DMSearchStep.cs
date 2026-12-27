namespace DreamMovers
{
    /// <summary>What a search wants from the monster now (<see cref="DMSpotSearch"/>).</summary>
    public enum DMSearchStep
    {
        /// <summary>Keep walking to the spot, or looking around there.</summary>
        Stay,
        /// <summary>Walk to the next spot.</summary>
        Next,
        /// <summary>Every spot was looked at.</summary>
        InVain,
        /// <summary>It took too long.</summary>
        GaveUp
    }
}
