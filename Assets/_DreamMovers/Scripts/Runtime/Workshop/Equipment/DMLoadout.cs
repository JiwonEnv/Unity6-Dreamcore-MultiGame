using System;
using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>What one player takes along: up to two items, as places in the equipment catalog.</summary>
    public struct DMLoadout : INetworkSerializable, IEquatable<DMLoadout>
    {
        public const int Slots = 2;

        public ulong Client;
        /// <summary>Place in the catalog + 1; 0 is an empty slot.</summary>
        byte first;
        byte second;
        /// <summary>One bit per slot: used in this dream.</summary>
        byte used;

        public bool IsEmpty => first == 0 && second == 0;
        public bool AnyUsed => used != 0;

        /// <summary>Place in the catalog, or -1.</summary>
        public int this[int slot]
        {
            get => (slot == 0 ? first : slot == 1 ? second : 0) - 1;
            set
            {
                if (slot == 0)
                {
                    first = (byte)(value + 1);
                }
                else
                {
                    second = (byte)(value + 1);
                }
                SetUsed(slot, false);
            }
        }

        public bool IsUsed(int slot) => (used & (1 << slot)) != 0;

        public void SetUsed(int slot, bool isUsed) => used = (byte)(isUsed ? used | (1 << slot) : used & ~(1 << slot));

        public int SlotOf(int item) => this[0] == item ? 0 : this[1] == item ? 1 : -1;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Client);
            serializer.SerializeValue(ref first);
            serializer.SerializeValue(ref second);
            serializer.SerializeValue(ref used);
        }

        public bool Equals(DMLoadout other) => Client == other.Client && first == other.first && second == other.second && used == other.used;
    }
}
