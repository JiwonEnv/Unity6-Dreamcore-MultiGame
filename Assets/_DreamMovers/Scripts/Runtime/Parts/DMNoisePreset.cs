using UnityEngine;

namespace DreamMovers
{
    /// <summary>How loud something is when it bumps into things (<see cref="DMBumpNoise"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Parts/Noise Preset (소음)", fileName = "DMNoise_New")]
    public class DMNoisePreset : ScriptableObject
    {
        [Tooltip("이 속도(m/s)보다 느리게 부딪히면 소리가 나지 않는다.")]
        [Min(0f)] public float quietSpeed = 1.5f;
        [Tooltip("이 속도(m/s)에서 가장 크게 들린다.")]
        [Min(0.1f)] public float loudSpeed = 8f;
        [Tooltip("소리가 들리는 거리(m): 가장 작은 소리 ~ 가장 큰 소리.")]
        public Vector2 radius = new Vector2(3f, 15f);
        [Tooltip("금이 갈 때는 소리가 이만큼 더 멀리 간다.")]
        [Min(1f)] public float crackMultiplier = 1.5f;
        [Tooltip("소리와 소리 사이의 최소 간격(초).")]
        [Min(0f)] public float cooldownSeconds = 0.3f;

        [Tooltip("부딪힐 때 플레이어가 듣는 소리 (소리 목록의 이름). 세게 부딪힐수록 크다.")]
        public DMSoundCue bumpSound = DMSoundCue.Bump;

        [Tooltip("이 무게(kg)부터는 아래의 무거운 소리가 난다.")]
        [Min(0f)] public float heavyFromKg = 10f;
        public DMSoundCue heavyBumpSound = DMSoundCue.BumpHeavy;

        static DMNoisePreset fallback;

        public static DMNoisePreset Default => fallback != null ? fallback : fallback = CreateInstance<DMNoisePreset>();
    }
}
