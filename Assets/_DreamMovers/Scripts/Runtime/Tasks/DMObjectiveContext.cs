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
        /// <summary>How many monsters were driven off so far, by whatever means.</summary>
        public readonly int MonstersDefeated;
        /// <summary>How many that can be in this dream at most.</summary>
        public readonly int MonstersTotal;
        /// <summary>Frightened antiques calmed so far, and how many were put into this dream.</summary>
        public readonly int Purified;
        public readonly int ScaredTotal;

        public DMObjectiveContext(int players, float liftKg, Func<DMValuableData, int> delivered, int stainsTotal, int stainsCleaned,
            int monstersDefeated, int monstersTotal, int purified = 0, int scaredTotal = 0)
        {
            Players = Mathf.Max(1, players);
            LiftKg = liftKg;
            Delivered = delivered;
            StainsTotal = stainsTotal;
            StainsCleaned = stainsCleaned;
            MonstersDefeated = monstersDefeated;
            MonstersTotal = monstersTotal;
            Purified = purified;
            ScaredTotal = scaredTotal;
        }
    }
}
