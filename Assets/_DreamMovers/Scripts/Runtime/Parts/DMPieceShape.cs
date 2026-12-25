namespace DreamMovers
{
    /// <summary>What the flying pieces are (<see cref="DMShardPlayer"/>). Never renumber.</summary>
    public enum DMPieceShape : byte
    {
        /// <summary>A broken triangle: falls and bounces.</summary>
        Shard = 0,
        /// <summary>A round tuft of cotton: slows down in the air and sinks.</summary>
        Puff = 1,
        /// <summary>A shard with a light of its own: seen in the dark, too.</summary>
        Spark = 2,
    }
}
