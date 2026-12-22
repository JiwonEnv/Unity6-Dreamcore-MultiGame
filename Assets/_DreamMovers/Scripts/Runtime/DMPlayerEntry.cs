using System;
using Unity.Collections;
using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>One player in the room: who, the name they picked and what their doll wears.</summary>
    public struct DMPlayerEntry : INetworkSerializable, IEquatable<DMPlayerEntry>
    {
        public ulong ClientId;
        public FixedString64Bytes Name;
        /// <summary>Their Steam account, 0 in rooms without Steam.</summary>
        public ulong SteamId;
        public DMLook Look;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ClientId);
            serializer.SerializeValue(ref Name);
            serializer.SerializeValue(ref SteamId);
            serializer.SerializeValue(ref Look);
        }

        public bool Equals(DMPlayerEntry other) => ClientId == other.ClientId && SteamId == other.SteamId && Name.Equals(other.Name) && Look.Equals(other.Look);

        public override bool Equals(object obj) => obj is DMPlayerEntry other && Equals(other);

        public override int GetHashCode() => ClientId.GetHashCode();
    }
}
