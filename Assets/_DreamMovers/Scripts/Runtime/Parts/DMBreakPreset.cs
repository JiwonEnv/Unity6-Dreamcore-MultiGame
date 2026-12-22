using UnityEngine;

namespace DreamMovers
{
    /// <summary>How easily something cracks and breaks (<see cref="DMBreakable"/>). One asset can serve many objects.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Parts/Break Preset (깨짐)", fileName = "DMBreak_New")]
    public class DMBreakPreset : ScriptableObject
    {
        [Tooltip("이 속도(m/s) 이상으로 부딪히면 금이 간다. 낮을수록 약하다. 골동품 데이터에 따로 적힌 값이 있으면 그 값을 쓴다.")]
        [Min(0.5f)] public float crackSpeed = 3.5f;
        [Tooltip("금이 이 횟수만큼 가면 깨진다.")]
        [Range(1, 20)] public int maxCracks = 3;
        [Tooltip("금이 한 번 갈 때 잃는 가치 비율. 더 세게 부딪히면 그만큼 더 잃는다.")]
        [Range(0f, 1f)] public float lossPerCrack = 0.15f;
        [Tooltip("깨지는 소리가 들리는 거리(m).")]
        [Min(0f)] public float breakNoiseRadius = 25f;

        [Tooltip("금이 갈 때 / 깨질 때 나는 소리 (소리 목록의 이름).")]
        public DMSoundCue crackSound = DMSoundCue.Crack;
        public DMSoundCue breakSound = DMSoundCue.Break;

        static DMBreakPreset fallback;

        /// <summary>The default numbers, for an object with no preset assigned.</summary>
        public static DMBreakPreset Default => fallback != null ? fallback : fallback = CreateInstance<DMBreakPreset>();
    }
}
