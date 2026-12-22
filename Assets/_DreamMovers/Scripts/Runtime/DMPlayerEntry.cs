using System;
using Unity.Collections;
using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>One player in the room: who, the nickname they joined with, the character they play and what it wears.</summary>
    public struct DMPlayerEntry : INetworkSerializable, IEquatable<DMPlayerEntry>
    {
        public ulong ClientId;
        public FixedString64Bytes Name;
        /// <summary>Their Steam account, 0 in rooms without Steam.</summary>
        public ulong SteamId;
        /// <summary>Index into <see cref="DMCharacters.All"/>; no two players share one.</summary>
        public byte Character;
        /// <summary>Color set of the clothes, 0..<see cref="DMCharacters.OutfitCount"/>-1 (waiting room wardrobe).</summary>
        public byte Outfit;
        /// <summary>Hat, 0..<see cref="DMCharacters.HatCount"/>-1 (waiting room wardrobe).</summary>
        public byte Hat;
        /// <summary>
        /// Done choosing the character (pressed Ready, or the choosing time ran out). From then on the character stays
        /// for the rest of the room. The host starts a dream only when everyone is.
        /// </summary>
        public bool Ready;
        /// <summary>Server time when a player still choosing is made ready with the character they have.</summary>
        public double ChooseUntil;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ClientId);
            serializer.SerializeValue(ref Name);
            serializer.SerializeValue(ref SteamId);
            serializer.SerializeValue(ref Character);
            serializer.SerializeValue(ref Outfit);
            serializer.SerializeValue(ref Hat);
            serializer.SerializeValue(ref Ready);
            serializer.SerializeValue(ref ChooseUntil);
        }

        public bool Equals(DMPlayerEntry other) => ClientId == other.ClientId && SteamId == other.SteamId && Name.Equals(other.Name) && Character == other.Character
            && Outfit == other.Outfit && Hat == other.Hat && Ready == other.Ready && ChooseUntil.Equals(other.ChooseUntil);

        public override bool Equals(object obj) => obj is DMPlayerEntry other && Equals(other);

        public override int GetHashCode() => ClientId.GetHashCode();
    }
}
