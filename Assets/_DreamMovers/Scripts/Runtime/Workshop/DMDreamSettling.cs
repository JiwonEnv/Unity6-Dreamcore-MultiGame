using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>Server: a dream is behind them. Whoever listens adds the equipment that is gone or worn by it.</summary>
    public class DMDreamSettling
    {
        /// <summary>It was played to its end; false when it was called off.</summary>
        public bool Finished;
        /// <summary>It ended badly.</summary>
        public bool Lost;
        /// <summary>Used up or lost.</summary>
        public readonly List<DMEquipmentData> Gone = new List<DMEquipmentData>();
        /// <summary>One dream older: each piece with the dreams it had left before.</summary>
        public readonly List<(DMEquipmentData Item, int Left)> Worn = new List<(DMEquipmentData, int)>();
    }
}
