using System;

namespace DreamMovers
{
    /// <summary>A pinned quest as written to the save file.</summary>
    [Serializable]
    public class DMSavedOffer
    {
        public string quest;
        public int seed;
    }
}
