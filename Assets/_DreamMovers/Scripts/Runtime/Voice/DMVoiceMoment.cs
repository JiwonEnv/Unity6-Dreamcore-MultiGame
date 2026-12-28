namespace DreamMovers
{
    /// <summary>What was going on around someone while they spoke (<see cref="DMVoiceMoments"/>). A new one: a value here and a line there.</summary>
    [System.Flags]
    public enum DMVoiceMoment : byte
    {
        None = 0,
        /// <summary>No friend close by.</summary>
        Alone = 1,
        /// <summary>Holding a thing with the thread.</summary>
        Carrying = 2,
        /// <summary>A monster is after someone right here.</summary>
        Hunted = 4,
        /// <summary>A friend close by had just stopped talking: most likely an answer.</summary>
        Answering = 8
    }
}
