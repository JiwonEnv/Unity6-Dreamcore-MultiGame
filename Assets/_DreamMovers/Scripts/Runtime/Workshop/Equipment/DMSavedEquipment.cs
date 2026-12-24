using System;
using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>How many of one piece of equipment the workshop has, as written to the save file.</summary>
    [Serializable]
    public class DMSavedEquipment
    {
        public string key;
        public int count;
        /// <summary>For something that wears out: how many dreams each piece still lasts.</summary>
        public List<int> dreamsLeft = new List<int>();
    }
}
