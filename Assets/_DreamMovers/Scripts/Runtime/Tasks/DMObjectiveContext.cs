using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>What the server knows about the round when it measures the tasks.</summary>
    public readonly struct DMObjectiveContext
    {
        /// <summary>Players the amounts are for (at least 1).</summary>
        public readonly int Players;
        /// <summary>The heaviest thing (kg) those still here could lift together.</summary>
        public readonly float LiftKg;
        /// <summary>How many of this antique have been handed over.</summary>
        public readonly Func<DMValuableData, int> Delivered;
        public readonly int StainsTotal;
        public readonly int StainsCleaned;

        public DMObjectiveContext(int players, float liftKg, Func<DMValuableData, int> delivered, int stainsTotal, int stainsCleaned)
        {
            Players = Mathf.Max(1, players);
            LiftKg = liftKg;
            Delivered = delivered;
            StainsTotal = stainsTotal;
            StainsCleaned = stainsCleaned;
        }
    }
}
