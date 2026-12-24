using System;
using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>The cosmetics one doll wears, one number (<see cref="DMCosmeticDatabase.IdOf"/>) per slot, 0 for nothing. A part of its <see cref="DMLook"/>.</summary>
    [Serializable]
    public struct DMWornCosmetics : INetworkSerializable, IEquatable<DMWornCosmetics>
    {
        public const int MostSlots = 8;

        /// <summary>A byte for each slot, the first slot lowest.</summary>
        public ulong packed;

        public byte this[int slot] => slot >= 0 && slot < MostSlots ? (byte)(packed >> (slot * 8)) : (byte)0;

        public DMWornCosmetics With(int slot, byte id)
        {
            if (slot < 0 || slot >= MostSlots)
            {
                return this;
            }
            int shift = slot * 8;
            return new DMWornCosmetics { packed = (packed & ~(0xFFul << shift)) | ((ulong)id << shift) };
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter => serializer.SerializeValue(ref packed);

        public bool Equals(DMWornCosmetics other) => packed == other.packed;

        public override bool Equals(object obj) => obj is DMWornCosmetics other && Equals(other);

        public override int GetHashCode() => packed.GetHashCode();
    }
}
