using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>Server: a dream is behind them. Whoever listens adds the equipment that is gone or comes home.</summary>
    public class DMDreamSettling
    {
        /// <summary>It was played to its end; false when it was called off.</summary>
        public bool Finished;
        /// <summary>It ended badly.</summary>
        public bool Lost;
        /// <summary>Used up or lost.</summary>
        public readonly List<DMEquipmentData> Gone = new List<DMEquipmentData>();
        /// <summary>Taken home: back on the shelf, or new there.</summary>
        public readonly List<DMEquipmentData> Home = new List<DMEquipmentData>();

        /// <summary>The tools that were taken along and did not come home, one entry for each.</summary>
        public List<DMEquipmentData> LostTools
        {
            get
            {
                List<DMEquipmentData> lost = Gone.FindAll(item => item.afterUse == DMEquipmentUse.TakenHome);
                Home.ForEach(item => lost.Remove(item));
                return lost;
            }
        }
    }
}
