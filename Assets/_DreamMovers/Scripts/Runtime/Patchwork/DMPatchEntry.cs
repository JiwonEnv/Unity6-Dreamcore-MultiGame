using System;
using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>A patch of the quilt as everyone in the room gets it: places in the lists of the workshop rules.</summary>
    public struct DMPatchEntry : INetworkSerializeByMemcpy, IEquatable<DMPatchEntry>
    {
        /// <summary>The quest is no longer in the game.</summary>
        public const byte Unknown = byte.MaxValue;

        public byte Quest;
        public byte Strength;

        public bool Equals(DMPatchEntry other) => Quest == other.Quest && Strength == other.Strength;
    }
}
