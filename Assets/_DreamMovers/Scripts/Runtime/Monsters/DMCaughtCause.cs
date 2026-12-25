using System;
using Unity.Collections;
using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>Who caught a doll and what gave it away; travels with its cotton ball.</summary>
    public struct DMCaughtCause : INetworkSerializeByMemcpy, IEquatable<DMCaughtCause>
    {
        public FixedString64Bytes Monster;
        public DMCaughtWhy Why;

        public DMCaughtCause(DMMonster monster, DMDoll doll)
        {
            Monster = monster.DisplayName;
            Why = monster.WhyCaught(doll);
        }

        public bool IsKnown => Why != DMCaughtWhy.Unknown;

        public bool Equals(DMCaughtCause other) => Why == other.Why && Monster.Equals(other.Monster);
        public override bool Equals(object obj) => obj is DMCaughtCause other && Equals(other);
        public override int GetHashCode() => ((int)Why * 397) ^ Monster.GetHashCode();
    }
}
