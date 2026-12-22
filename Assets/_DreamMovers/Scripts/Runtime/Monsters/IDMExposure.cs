namespace DreamMovers
{
    /// <summary>
    /// Something on a doll that makes it easier or harder to notice. The doll multiplies all of them, so a new reason is a new
    /// part on its prefab and no monster has to know about it.
    /// </summary>
    public interface IDMExposure
    {
        /// <summary>How fast eyes notice it (1: no change).</summary>
        float SpotScale { get; }

        /// <summary>How far its footsteps are heard (1: no change).</summary>
        float FootstepScale { get; }
    }
}
