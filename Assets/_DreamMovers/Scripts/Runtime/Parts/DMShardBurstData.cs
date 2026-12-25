using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>One burst of shards, sent once from the server to every machine.</summary>
    public struct DMShardBurstData : INetworkSerializable
    {
        public DMPieceShape Shape;
        public Vector3 Position;
        public Quaternion Rotation;
        /// <summary>The broken object's full size (m): shards start inside this box.</summary>
        public Vector3 Size;
        public Color32 Tint;
        public byte Count;
        public float PieceSize;
        public float Speed;
        public float Lifetime;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Shape);
            serializer.SerializeValue(ref Position);
            serializer.SerializeValue(ref Rotation);
            serializer.SerializeValue(ref Size);
            serializer.SerializeValue(ref Tint);
            serializer.SerializeValue(ref Count);
            serializer.SerializeValue(ref PieceSize);
            serializer.SerializeValue(ref Speed);
            serializer.SerializeValue(ref Lifetime);
        }
    }
}
