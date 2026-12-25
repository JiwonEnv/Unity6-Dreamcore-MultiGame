namespace DreamMovers
{
    /// <summary>Moments of a round with a burst of pieces of their own (<see cref="DMMomentLooks"/>). Never renumber.</summary>
    public enum DMMoment : byte
    {
        Delivered = 0,
        Caught = 1,
        Revived = 2,
    }
}
