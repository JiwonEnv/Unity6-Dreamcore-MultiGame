using UnityEngine;

namespace DreamMovers
{
    /// <summary>A leg of a placeholder body: the joint it swings from, and when in the walk it comes forward.</summary>
    public readonly struct DMLeg
    {
        public readonly Transform Hip;
        /// <summary>0: comes down with the even steps, 1: with the odd ones.</summary>
        public readonly int Beat;

        public DMLeg(Transform hip, int beat)
        {
            Hip = hip;
            Beat = beat;
        }
    }
}
