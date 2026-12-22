using System;
using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>
    /// What one doll wears, picked piece by piece at the wardrobe: numbers into <see cref="DMWardrobeData"/>'s lists.
    /// Any mix goes, and friends may wear the same.
    /// </summary>
    [Serializable]
    public struct DMLook : INetworkSerializable, IEquatable<DMLook>
    {
        /// <summary>The clothes with animal ears.</summary>
        public byte costume;
        public byte color;
        public byte hat;

        public DMLook(int costume, int color, int hat)
        {
            this.costume = (byte)costume;
            this.color = (byte)color;
            this.hat = (byte)hat;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref costume);
            serializer.SerializeValue(ref color);
            serializer.SerializeValue(ref hat);
        }

        public bool Equals(DMLook other) => costume == other.costume && color == other.color && hat == other.hat;

        public override bool Equals(object obj) => obj is DMLook other && Equals(other);

        public override int GetHashCode() => (costume << 16) | (color << 8) | hat;

        public override string ToString() => $"{costume}/{color}/{hat}";
    }
}
