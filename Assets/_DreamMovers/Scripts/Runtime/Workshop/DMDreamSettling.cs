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
        /// <summary>Used up: gone, and nobody misses it.</summary>
        public readonly List<DMEquipmentData> UsedUp = new List<DMEquipmentData>();
        /// <summary>Left the shelf with the dolls. What is not in <see cref="Home"/> as well is lost.</summary>
        public readonly List<DMEquipmentData> Taken = new List<DMEquipmentData>();
        /// <summary>Was at the way out: back on the shelf, or new there.</summary>
        public readonly List<DMEquipmentData> Home = new List<DMEquipmentData>();

        /// <summary>What was taken along and did not come home, one entry for each.</summary>
        public List<DMEquipmentData> LeftBehind
        {
            get
            {
                var lost = new List<DMEquipmentData>(Taken);
                Home.ForEach(item => lost.Remove(item));
                return lost;
            }
        }
    }
}
