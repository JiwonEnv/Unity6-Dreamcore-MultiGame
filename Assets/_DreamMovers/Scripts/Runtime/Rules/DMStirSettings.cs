using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>When and how the dream stirs (<see cref="DMDreamStir"/>, GDD 4.4).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Dream Stir Settings (꿈 뒤척임)", fileName = "DMStirSettings_New")]
    public class DMStirSettings : ScriptableObject
    {
        [Tooltip("제한 시간이 있는 꿈에서만 뒤척인다. 안정도가 이 값 아래로 내려갈 때마다 한 번씩 뒤척인다 (큰 값부터).")]
        public List<float> thresholds = new List<float> { 0.5f, 0.25f };
        [Range(0.5f, 10f)] public float seconds = 3f;
        [Tooltip("중력이 기우는 각도. 크면 물건이 빨리 굴러 깨지기 쉽다.")]
        [Range(0f, 30f)] public float tiltDegrees = 8f;
        [Tooltip("뒤척이는 동안 기우는 방향이 도는 각도.")]
        [Range(0f, 360f)] public float sweepDegrees = 70f;
        [Tooltip("화면이 같이 기우는 정도 (1 = 중력과 똑같이).")]
        [Range(0f, 1f)] public float cameraTiltShare = 0.5f;

        [Header("화면 흔들림")]
        [Tooltip("흔들림 세기 (0~1). 0이면 흔들지 않는다. 실제 흔들림은 이 값의 제곱이라 작은 값은 아주 약하다.")]
        [Range(0f, 1f)] public float trauma;
        public DMShakeSettings shake = new DMShakeSettings();

        [Tooltip("화면에 뜨는 말.")]
        public string warningText = "꿈이 뒤척인다…";
    }
}
