namespace DreamMovers
{
    /// <summary>What a special request can ask for (<see cref="DMFavors"/> watches it). Saved in assets as a number: add new ones at the end.</summary>
    public enum DMFavorRule : byte
    {
        /// <summary>No antique breaks. A crack is fine.</summary>
        NothingBroken,
        /// <summary>Nobody bursts.</summary>
        NobodyCaught,
        /// <summary>No monster sets off after a doll it saw.</summary>
        NobodyChased,
        /// <summary>So many antiques nobody asked for on the music box, too.</summary>
        ExtraAntiques
    }
}
