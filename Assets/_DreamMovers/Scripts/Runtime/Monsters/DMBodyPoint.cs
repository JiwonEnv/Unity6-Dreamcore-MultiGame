using UnityEngine;

namespace DreamMovers
{
    /// <summary>A part of a doll's body that eyes can catch: where, and how much of the whole doll it is.</summary>
    public readonly struct DMBodyPoint
    {
        public readonly Vector3 Position;
        /// <summary>All of a doll's parts together are 1.</summary>
        public readonly float Weight;
        /// <summary>Nothing right above it. Under a desk or a shelf a part does not show.</summary>
        public readonly bool InOpen;

        public DMBodyPoint(Vector3 position, float weight, bool inOpen)
        {
            Position = position;
            Weight = weight;
            InOpen = inOpen;
        }
    }
}
