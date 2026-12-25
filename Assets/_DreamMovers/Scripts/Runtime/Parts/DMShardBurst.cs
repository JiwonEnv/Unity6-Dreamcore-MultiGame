using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: leaves shards when it breaks, and a few chips where a hit cracked it. The server tells every machine once where, how big and what color
    /// (<see cref="DMRoundEffects"/>), and each draws its own shards (<see cref="DMShardPlayer"/>). Needs <see cref="DMBreakable"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMBreakable))]
    public class DMShardBurst : MonoBehaviour
    {
        /// <summary>The size (m) that gets the most shards.</summary>
        const float LargestItem = 1.2f;

        [SerializeField] DMShardPreset preset;
        [Tooltip("파편 색. 골동품은 데이터의 색을 자동으로 쓴다.")]
        [SerializeField] Color color = Color.white;
        [Tooltip("물건 크기(m). 0이면 보이는 모양에서 잰다.")]
        [SerializeField] Vector3 size;

        DMBreakable breakable;

        void Awake() => breakable = GetComponent<DMBreakable>();

        void OnEnable()
        {
            breakable.Broke += Burst;
            breakable.Cracked += Chip;
        }

        void OnDisable()
        {
            breakable.Broke -= Burst;
            breakable.Cracked -= Chip;
        }

        /// <summary>From an antique's data. A null preset keeps the assigned one.</summary>
        public void Configure(DMShardPreset newPreset, Color newColor, Vector3 newSize)
        {
            if (newPreset != null)
            {
                preset = newPreset;
            }
            color = newColor;
            size = newSize;
        }

        DMShardPreset Preset => preset != null ? preset : DMShardPreset.Default;

        Vector3 Box()
        {
            if (size != Vector3.zero)
            {
                return size;
            }
            var look = GetComponentInChildren<Renderer>();
            return look != null ? look.bounds.size : Vector3.one * 0.3f;
        }

        void Chip(float loss, Vector3 at)
        {
            // Off the floor, or half of them would start under it.
            const float lift = 0.06f;
            DMShardPreset p = Preset;
            if (p.chips <= 0)
            {
                return;
            }
            Vector3 box = Box();
            DMRoundEffects.Shatter(new DMShardBurstData
            {
                Position = at + Vector3.up * lift,
                Rotation = transform.rotation,
                // All around the hit part: from the point itself the item would hide them.
                Size = Vector3.one * Mathf.Min(box.x, box.y, box.z),
                Tint = color,
                Count = (byte)p.chips,
                PieceSize = Mathf.Max(box.x, box.y, box.z) * p.pieceShare * p.chipShare,
                Speed = p.speed,
                Lifetime = p.chipLifetime
            });
        }

        void Burst()
        {
            DMShardPreset p = Preset;
            Vector3 box = Box();
            float longest = Mathf.Max(box.x, box.y, box.z);
            DMRoundEffects.Shatter(new DMShardBurstData
            {
                Position = transform.position,
                Rotation = transform.rotation,
                Size = box,
                Tint = color,
                Count = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(p.count.x, p.count.y, longest / LargestItem)), 1, 100),
                PieceSize = longest * p.pieceShare,
                Speed = p.speed,
                Lifetime = p.lifetime
            });
        }
    }
}
