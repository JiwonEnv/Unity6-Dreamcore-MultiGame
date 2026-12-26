using System;
using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>Who got which title, and for how much.</summary>
    public struct DMTitleAward : INetworkSerializeByMemcpy, IEquatable<DMTitleAward>
    {
        public ulong ClientId;
        public int Amount;
        /// <summary>Its place in the <see cref="DMTitleSet"/>.</summary>
        public int Title;

        public bool Equals(DMTitleAward other) => ClientId == other.ClientId && Amount == other.Amount && Title == other.Title;
        public override bool Equals(object obj) => obj is DMTitleAward other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(ClientId, Amount, Title);
    }
}
