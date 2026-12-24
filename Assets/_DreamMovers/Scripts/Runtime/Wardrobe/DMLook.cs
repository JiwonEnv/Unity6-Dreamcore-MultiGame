using System;
using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>
    /// What one doll wears, picked piece by piece at the wardrobe: numbers into <see cref="DMWardrobeData"/>'s lists.
    /// Any mix goes, and friends may wear the same. On top of that come the cosmetics of the collection.
    /// </summary>
    [Serializable]
    public struct DMLook : INetworkSerializable, IEquatable<DMLook>
    {
        /// <summary>The clothes with animal ears.</summary>
        public byte costume;
        public byte color;
        public byte hat;
        /// <summary>Cosmetics from the player's collection (<see cref="DMCollection"/>).</summary>
        public DMWornCosmetics extras;

        public DMLook(int costume, int color, int hat, DMWornCosmetics extras = default)
        {
            this.costume = (byte)costume;
            this.color = (byte)color;
            this.hat = (byte)hat;
            this.extras = extras;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref costume);
            serializer.SerializeValue(ref color);
            serializer.SerializeValue(ref hat);
            extras.NetworkSerialize(serializer);
        }

        public bool Equals(DMLook other) => costume == other.costume && color == other.color && hat == other.hat && extras.Equals(other.extras);

        public override bool Equals(object obj) => obj is DMLook other && Equals(other);

        public override int GetHashCode() => ((costume << 16) | (color << 8) | hat) ^ extras.GetHashCode();

        public override string ToString() => extras.packed == 0 ? $"{costume}/{color}/{hat}" : $"{costume}/{color}/{hat}+{extras.packed:x}";
    }
}
