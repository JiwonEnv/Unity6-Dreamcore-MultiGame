using UnityEngine;

namespace DreamMovers
{
    /// <summary>How a held object turns when its holder rotates it (<see cref="DMRotatable"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Parts/Rotate Preset (잡고 돌리기)", fileName = "DMRotate_New")]
    public class DMRotatePreset : ScriptableObject
    {
        [Tooltip("시점이 1도 움직일 마우스 거리에 물건이 몇 도 돌지.")]
        [Range(0.2f, 10f)] public float degreesPerLookDegree = 2.5f;
        [Tooltip("원하는 방향으로 돌아가는 힘. 높을수록 빨리 따라온다.")]
        [Range(2f, 30f)] public float frequency = 12f;
        [Tooltip("1이면 흔들림 없이 멈춘다. 낮으면 출렁인다.")]
        [Range(0.2f, 2f)] public float dampingRatio = 1f;
        [Tooltip("회전 가속도 한계(rad/s²). 무거운 물건은 드는 힘에 비례해 더 느리게 돈다.")]
        [Min(1f)] public float maxAcceleration = 160f;

        static DMRotatePreset fallback;

        public static DMRotatePreset Default => fallback != null ? fallback : fallback = CreateInstance<DMRotatePreset>();
    }
}
