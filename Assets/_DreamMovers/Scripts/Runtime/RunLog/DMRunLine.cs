using UnityEngine;

namespace DreamMovers
{
    /// <summary>One moment of a run, for its log.</summary>
    public struct DMRunLine
    {
        /// <summary>Seconds since the dream began.</summary>
        public float Time;
        public DMRunEvent Event;
        /// <summary>A player's place in the room, from 1; 0 = nobody in particular. Never their name.</summary>
        public int Player;
        /// <summary>Which monster; empty = none.</summary>
        public string Monster;
        public Vector3 At;
        public string Detail;
    }
}
