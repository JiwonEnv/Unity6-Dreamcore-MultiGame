using System;
using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>A quest pinned to the board: which one of the board's list, and the seed of its map.</summary>
    [Serializable]
    public struct DMQuestOffer : INetworkSerializable, IEquatable<DMQuestOffer>
    {
        /// <summary>The quest's key (its asset name), so a saved board survives a reordered list.</summary>
        public Unity.Collections.FixedString64Bytes Key;
        public int Seed;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Key);
            serializer.SerializeValue(ref Seed);
        }

        public bool Equals(DMQuestOffer other) => Key.Equals(other.Key) && Seed == other.Seed;
    }
}
