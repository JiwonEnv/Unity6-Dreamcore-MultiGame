namespace DreamMovers
{
    /// <summary>
    /// Kinds of dream tasks (GDD 2.5: carrying, cleaning, purifying, exterminating, weighted per dream).
    /// Synced as a byte, so append new kinds at the end.
    /// </summary>
    public enum DMObjectiveKind : byte
    {
        Carry,
        Clean,
        Purify,
        Defeat
    }
}
