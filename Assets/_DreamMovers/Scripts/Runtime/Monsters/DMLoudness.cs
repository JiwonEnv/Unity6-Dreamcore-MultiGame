namespace DreamMovers
{
    /// <summary>How a sound comes across to something with ears (<see cref="DMHearingSettings.InTheOpen"/>).</summary>
    public enum DMLoudness : byte
    {
        Unheard = 0,
        /// <summary>It turns toward it; a second one soon after counts as loud.</summary>
        Faint = 1,
        Loud = 2,
    }
}
