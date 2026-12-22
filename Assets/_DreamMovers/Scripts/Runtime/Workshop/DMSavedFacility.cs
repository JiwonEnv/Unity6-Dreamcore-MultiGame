using System;

namespace DreamMovers
{
    /// <summary>How far one facility is repaired, as written to the save file.</summary>
    [Serializable]
    public class DMSavedFacility
    {
        public string key;
        public int level;
    }
}
