using UnityEngine;

namespace DreamMovers
{
    /// <summary>What a spot of a dream's ground is for.</summary>
    public enum DMSpotKind
    {
        /// <summary>A thing on the floor: an antique, a stain, a tool that lies around.</summary>
        Item,
        /// <summary>A narrow wardrobe, for one doll.</summary>
        HideSmall,
        /// <summary>A wide wardrobe, for two.</summary>
        HideLarge,
        /// <summary>Where the bell horse begins.</summary>
        Guard,
        /// <summary>Where the butler passes on its round, in this order; it begins at the first.</summary>
        Patrol
    }

    /// <summary>One spot of a dream's ground, in world space, on the floor.</summary>
    public struct DMSpot
    {
        public Pose Pose;
        /// <summary>The key of the room it is in (<see cref="DMRoomNames"/>), or null.</summary>
        public string Room;
    }
}
