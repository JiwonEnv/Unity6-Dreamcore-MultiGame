using System;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    public enum DMStainOrigin : byte
    {
        Placed,
        Spawned,
        Smear,
        Footprint
    }

    /// <summary>Stable, replicated stain ledger entry.</summary>
    public struct DMStainState : INetworkSerializable, IEquatable<DMStainState>
    {
        public ushort Id;
        public Vector3 Position;
        public Vector3 Normal;
        public float Diameter;
        public byte TypeIndex;
        public byte Remaining;
        public DMStainOrigin Origin;
        public void NetworkSerialize<T>(BufferSerializer<T> serializer)
            where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref Position);
            serializer.SerializeValue(ref Normal);
            serializer.SerializeValue(ref Diameter);
            serializer.SerializeValue(ref TypeIndex);
            serializer.SerializeValue(ref Remaining);
            serializer.SerializeValue(ref Origin);
        }

        public bool Equals(DMStainState other) => Id == other.Id && Position == other.Position && Normal == other.Normal && Diameter == other.Diameter && TypeIndex == other.TypeIndex && Remaining == other.Remaining && Origin == other.Origin;
        public override bool Equals(object obj) => obj is DMStainState other && Equals(other);
        public override int GetHashCode() => Id.GetHashCode();
    }
}
