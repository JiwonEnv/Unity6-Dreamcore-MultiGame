using System;

namespace DreamMovers
{
    /// <summary>How many of one piece of equipment the workshop has, as written to the save file.</summary>
    [Serializable]
    public class DMSavedEquipment
    {
        public string key;
        public int count;
    }
}
