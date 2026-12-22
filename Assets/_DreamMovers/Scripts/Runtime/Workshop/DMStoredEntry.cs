using System;
using Unity.Collections;
using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>One antique kept in the workshop, as every machine sees it.</summary>
    public struct DMStoredEntry : INetworkSerializable, IEquatable<DMStoredEntry>
    {
        public int Id;
        public DMValuableSpec Spec;
        public int Remaining;
        public byte Cracks;
        public byte MaxCracks;

        public static DMStoredEntry From(DMStoredItem item)
        {
            var name = new FixedString64Bytes();
            name.CopyFromTruncated(item.name ?? string.Empty);
            return new DMStoredEntry
            {
                Id = item.id,
                Spec = new DMValuableSpec
                {
                    Name = name,
                    Shape = item.shape,
                    Size = item.size,
                    MassKg = item.massKg,
                    Value = item.fullValue,
                    Tint = item.tint,
                    Roughness = item.roughness,
                    Metallic = item.metallic
                },
                Remaining = item.remaining,
                Cracks = (byte)item.cracks,
                MaxCracks = (byte)item.maxCracks
            };
        }

        public DMMerchantItem ToMerchantItem() => new DMMerchantItem(Id, Spec.Name.ToString(), Spec.Value, Remaining, Cracks, MaxCracks);

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref Spec);
            serializer.SerializeValue(ref Remaining);
            serializer.SerializeValue(ref Cracks);
            serializer.SerializeValue(ref MaxCracks);
        }

        public bool Equals(DMStoredEntry other) => Id == other.Id && Spec.Equals(other.Spec) && Remaining == other.Remaining
            && Cracks == other.Cracks && MaxCracks == other.MaxCracks;
    }
}
