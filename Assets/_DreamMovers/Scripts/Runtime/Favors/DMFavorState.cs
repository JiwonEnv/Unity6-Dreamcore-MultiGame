namespace DreamMovers
{
    public enum DMFavorState : byte
    {
        /// <summary>Not decided yet.</summary>
        Open,
        Kept,
        /// <summary>It cannot be kept any more in this dream.</summary>
        Missed
    }
}
