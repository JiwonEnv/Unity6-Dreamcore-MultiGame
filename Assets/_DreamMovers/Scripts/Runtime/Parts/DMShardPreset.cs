using UnityEngine;

namespace DreamMovers
{
    /// <summary>The shards something leaves when it breaks (<see cref="DMShardBurst"/>). Looks only: nothing here is simulated on the server.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Parts/Shard Preset (파편)", fileName = "DMShard_New")]
    public class DMShardPreset : ScriptableObject
    {
        [Tooltip("파편 개수: 가장 작은 물건 ~ 가장 큰 물건(1.2m).")]
        public Vector2Int count = new Vector2Int(10, 32);
        [Tooltip("파편이 남아 있는 시간(초). 마지막에 작아지며 사라진다.")]
        [Range(0.5f, 15f)] public float lifetime = 4f;
        [Tooltip("튀는 속도(m/s).")]
        [Range(0f, 10f)] public float speed = 2f;
        [Tooltip("파편 크기 = 물건의 가장 긴 변 × 이 비율.")]
        [Range(0.02f, 0.5f)] public float pieceShare = 0.16f;

        [Header("금이 갈 때 (깨지지는 않음)")]
        [Tooltip("맞은 자리에서 떨어지는 조각 수. 0이면 없음.")]
        [Range(0, 20)] public int chips = 10;
        [Tooltip("조각이 남아 있는 시간(초).")]
        [Range(0.2f, 10f)] public float chipLifetime = 1.6f;
        [Tooltip("조각 크기 = 깨질 때 파편 크기 × 이 비율.")]
        [Range(0.1f, 1f)] public float chipShare = 0.6f;

        static DMShardPreset fallback;

        public static DMShardPreset Default => fallback != null ? fallback : fallback = CreateInstance<DMShardPreset>();
    }
}
