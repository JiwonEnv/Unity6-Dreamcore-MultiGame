using System;
using Unity.Collections;
using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>One toy that went into the basket: who threw it, and from how far.</summary>
    public struct DMToss : INetworkSerializeByMemcpy, IEquatable<DMToss>
    {
        /// <summary>Kept as a name: the record stays when its thrower leaves.</summary>
        public FixedString64Bytes Name;
        public float Meters;

        public bool Equals(DMToss other) => Name.Equals(other.Name) && Meters == other.Meters;
    }
}
