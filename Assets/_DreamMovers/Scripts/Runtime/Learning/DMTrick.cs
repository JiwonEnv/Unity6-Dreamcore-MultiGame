namespace DreamMovers
{
    /// <summary>Something players do again and again to get the better of a monster. Assets and the network keep the number: add new ones at the end (16 at most).</summary>
    public enum DMTrick : byte
    {
        /// <summary>Climbing into a wardrobe while something is after them.</summary>
        Hiding = 0,
        /// <summary>Keeping low until it thinks it was nothing.</summary>
        Sneaking = 1,
        /// <summary>Sending it after a decoy.</summary>
        Decoy = 2,
        /// <summary>Making it reel with a blow or a shot.</summary>
        Striking = 3,
        /// <summary>Shaking it off around the same place.</summary>
        Losing = 4,
    }
}
