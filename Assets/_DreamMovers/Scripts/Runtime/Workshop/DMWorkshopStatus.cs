using System;
using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>The workshop's numbers as every machine sees them.</summary>
    public struct DMWorkshopStatus : INetworkSerializable, IEquatable<DMWorkshopStatus>
    {
        /// <summary>A run is under way: dreams end in the workshop and are settled there.</summary>
        public bool Open;
        /// <summary>There is progress to go on with (shown in the waiting room).</summary>
        public bool Started;
        public int Money;
        public int Reputation;
        public int RoundsPlayed;
        public int Bill;
        public bool PaymentDay;
        public bool MerchantHere;
        /// <summary>He comes on this visit to the workshop, but is not here yet.</summary>
        public bool MerchantOnHisWay;
        public int NextPayment;
        /// <summary>0: there is nothing to pay, ever.</summary>
        public int RoundsToPayment;
        public int RoundsToMerchant;
        /// <summary>Place of the chosen strength in the rules' list.</summary>
        public byte Strength;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Open);
            serializer.SerializeValue(ref Started);
            serializer.SerializeValue(ref Money);
            serializer.SerializeValue(ref Reputation);
            serializer.SerializeValue(ref RoundsPlayed);
            serializer.SerializeValue(ref Bill);
            serializer.SerializeValue(ref PaymentDay);
            serializer.SerializeValue(ref MerchantHere);
            serializer.SerializeValue(ref MerchantOnHisWay);
            serializer.SerializeValue(ref NextPayment);
            serializer.SerializeValue(ref RoundsToPayment);
            serializer.SerializeValue(ref RoundsToMerchant);
            serializer.SerializeValue(ref Strength);
        }

        public bool Equals(DMWorkshopStatus other) => Open == other.Open && Started == other.Started && Money == other.Money
            && Reputation == other.Reputation && RoundsPlayed == other.RoundsPlayed && Bill == other.Bill
            && PaymentDay == other.PaymentDay && MerchantHere == other.MerchantHere && MerchantOnHisWay == other.MerchantOnHisWay && NextPayment == other.NextPayment
            && RoundsToPayment == other.RoundsToPayment && RoundsToMerchant == other.RoundsToMerchant && Strength == other.Strength;
    }
}
