using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Something that is on the shelf when a run begins.</summary>
    [Serializable]
    public class DMStartEquipment
    {
        public DMEquipmentData item;
        [Min(1)] public int count = 1;
    }
}
