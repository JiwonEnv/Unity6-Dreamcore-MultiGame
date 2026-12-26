using System;

namespace DreamMovers
{
    /// <summary>One kind of antique this player has brought home. There is one as soon as the first came along.</summary>
    [Serializable]
    public class DMAntiqueRecord
    {
        /// <summary>The <see cref="DMValuableData"/>'s asset name.</summary>
        public string antique;
        public int brought;
        /// <summary>The most one of them was worth on coming home.</summary>
        public int best;
        /// <summary>Its card was not looked at yet.</summary>
        public bool fresh = true;
    }
}
