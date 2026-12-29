using System;
using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>What one dream did to the workshop, for the result screen.</summary>
    public struct DMRoundSettlement : INetworkSerializable, IEquatable<DMRoundSettlement>
    {
        /// <summary>Rounds finished in this run, this one included; 0 = nothing to show.</summary>
        public int Round;
        public bool Success;
        public DMGameOverReason GameOver;
        /// <summary>Antiques brought home, or lost with the dream.</summary>
        public int LootCount;
        public int LootValue;
        public int Reward;
        /// <summary>For keeping the special request, on top of the reward.</summary>
        public int FavorReward;
        /// <summary>Which tools came home and which were lost, a bit for each place in the equipment catalog.</summary>
        public uint ToolsHome;
        public uint ToolsLost;
        public int RepairFee;
        public int ReputationChange;
        public int Money;
        /// <summary>Still to be paid before the next dream.</summary>
        public int Bill;
        public bool PaymentDay;
        /// <summary>The merchant comes by on the visit after this round.</summary>
        public bool MerchantDay;

        public bool IsSet => Round > 0;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Round);
            serializer.SerializeValue(ref Success);
            serializer.SerializeValue(ref GameOver);
            serializer.SerializeValue(ref LootCount);
            serializer.SerializeValue(ref LootValue);
            serializer.SerializeValue(ref Reward);
            serializer.SerializeValue(ref FavorReward);
            serializer.SerializeValue(ref ToolsHome);
            serializer.SerializeValue(ref ToolsLost);
            serializer.SerializeValue(ref RepairFee);
            serializer.SerializeValue(ref ReputationChange);
            serializer.SerializeValue(ref Money);
            serializer.SerializeValue(ref Bill);
            serializer.SerializeValue(ref PaymentDay);
            serializer.SerializeValue(ref MerchantDay);
        }

        public bool Equals(DMRoundSettlement other) => Round == other.Round && Success == other.Success && GameOver == other.GameOver
            && LootCount == other.LootCount && LootValue == other.LootValue && Reward == other.Reward && FavorReward == other.FavorReward && RepairFee == other.RepairFee
            && ToolsHome == other.ToolsHome && ToolsLost == other.ToolsLost
            && ReputationChange == other.ReputationChange && Money == other.Money && Bill == other.Bill
            && PaymentDay == other.PaymentDay && MerchantDay == other.MerchantDay;
    }
}
