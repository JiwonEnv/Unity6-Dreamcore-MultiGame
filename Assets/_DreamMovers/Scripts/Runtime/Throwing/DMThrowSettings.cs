using UnityEngine;

namespace DreamMovers
{
    /// <summary>How hard a doll throws what hangs on its thread (<see cref="DMThrow"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Doll/Throw Settings (던지기)", fileName = "DMThrow_New")]
    public class DMThrowSettings : ScriptableObject
    {
        [Tooltip("끄면 던지기가 없어지고, 놓기만 할 수 있다.")]
        public bool enabled = true;

        [Header("세기")]
        [Tooltip("가벼운 물건이 날아가는 가장 빠른 속도(m/s).")]
        [Min(0.1f)] public float fastest = 9f;
        [Tooltip("온 힘(kg × m/s). 무거울수록 이만큼을 무게로 나눈 만큼 느려진다. 45면 9kg은 5m/s, 30kg은 1.5m/s.")]
        [Min(1f)] public float push = 45f;
        [Tooltip("톡 누르기만 했을 때의 세기(가장 셀 때에 견준 비율).")]
        [Range(0f, 1f)] public float least = 0.2f;
        [Tooltip("이만큼(초) 누르고 있으면 가장 세다.")]
        [Min(0.05f)] public float windUpSeconds = 0.8f;
        [Tooltip("몸이나 물건이 이미 그쪽으로 움직이고 있으면 이만큼(m/s)까지 더해진다. 친구와 같이 던질 때도 이만큼 더해진다.")]
        [Min(0f)] public float carriedOver = 4f;

        [Header("보이고 들리는 것")]
        [Tooltip("힘을 모으는 동안 물건을 몸 쪽으로 이만큼(m) 당긴다. 친구들도 곧 날아올 것을 알아본다.")]
        [Range(0f, 1f)] public float drawBack = 0.35f;
        [Tooltip("조준점 고리.")]
        public DMToolHudData hud;
        [Tooltip("날아갈 길을 점선으로 보인다. 던지는 사람만 본다.")]
        public bool showPath = true;
        public Material pathMaterial;
        public DMSoundCue sound = DMSoundCue.Thrown;

        /// <summary>How fast it leaves (m/s), wound up this far (0..1).</summary>
        public float SpeedFor(float massKg, float power) =>
            Mathf.Min(fastest, push / Mathf.Max(massKg, 0.01f)) * Mathf.Lerp(least, 1f, Mathf.Clamp01(power));
    }
}
