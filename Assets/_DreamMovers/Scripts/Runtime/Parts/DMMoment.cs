namespace DreamMovers
{
    /// <summary>Moments of a round with a burst of pieces of their own (<see cref="DMMomentLooks"/>). Never renumber.</summary>
    public enum DMMoment : byte
    {
        Delivered = 0,
        Caught = 1,
        Revived = 2,
        /// <summary>The last of a stain is gone.</summary>
        Cleaned = 3,
        /// <summary>A dirty mop is clean again.</summary>
        Rinsed = 4,
    }
}
