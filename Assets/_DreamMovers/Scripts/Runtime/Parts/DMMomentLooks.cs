using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The pieces that fly at each moment: a delivery's gold, the cotton of a caught doll. Looks only.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Rules/Moment Looks (순간 효과)", fileName = "DMMomentLooks_New")]
    public class DMMomentLooks : ScriptableObject
    {
        [Serializable]
        public class Look
        {
            public DMMoment moment;
            [Tooltip("Shard: 깨진 조각. Puff: 천천히 가라앉는 솜. Spark: 스스로 빛나는 조각.")]
            public DMPieceShape shape;
            public Color color = Color.white;
            [Tooltip("조각 수. 0이면 없음.")]
            [Range(0, 60)] public int count = 16;
            [Tooltip("조각 크기(m).")]
            [Range(0.01f, 0.3f)] public float pieceSize = 0.05f;
            [Tooltip("튀는 속도(m/s).")]
            [Range(0f, 10f)] public float speed = 2f;
            [Tooltip("남아 있는 시간(초).")]
            [Range(0.1f, 10f)] public float lifetime = 1.2f;
        }

        public List<Look> looks = new List<Look>();

        [Header("납품")]
        public DMDeliveryLook delivery = new DMDeliveryLook();

        /// <summary>What to draw for a moment somewhere inside this box (m); false when it has no look.</summary>
        public bool TryBurst(DMMoment moment, Vector3 at, Vector3 box, out DMShardBurstData burst)
        {
            Look look = looks.Find(l => l.moment == moment);
            burst = default;
            if (look == null || look.count == 0)
            {
                return false;
            }
            burst = new DMShardBurstData
            {
                Shape = look.shape,
                Position = at,
                Rotation = Quaternion.identity,
                Size = box,
                Tint = look.color,
                Count = (byte)look.count,
                PieceSize = look.pieceSize,
                Speed = look.speed,
                Lifetime = look.lifetime
            };
            return true;
        }
    }
}
