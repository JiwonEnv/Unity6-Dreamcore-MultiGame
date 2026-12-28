using System;

namespace DreamMovers
{
    /// <summary>A patch of the quilt as written to the save file: the dream it is from, by asset names.</summary>
    [Serializable]
    public class DMSavedPatch
    {
        public string quest;
        /// <summary>Empty: a dream of the usual strength.</summary>
        public string strength;
    }
}
