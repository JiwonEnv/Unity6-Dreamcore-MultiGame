using System;
using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>One player would like to go on this quest.</summary>
    public struct DMQuestWish : INetworkSerializable, IEquatable<DMQuestWish>
    {
        public ulong Client;
        public DMQuestOffer Offer;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Client);
            serializer.SerializeValue(ref Offer);
        }

        public bool Equals(DMQuestWish other) => Client == other.Client && Offer.Equals(other.Offer);
    }
}
