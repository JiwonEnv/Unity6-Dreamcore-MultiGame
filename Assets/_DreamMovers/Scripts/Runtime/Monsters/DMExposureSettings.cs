using UnityEngine;

namespace DreamMovers
{
    /// <summary>How what a doll is doing changes how easily it is noticed (<see cref="DMDollExposure"/>). All 1: no difference yet.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Doll Exposure (들키기 쉬움)", fileName = "DMExposure_New")]
    public class DMExposureSettings : ScriptableObject
    {
        [Header("눈에 띄는 정도 (1 = 그대로, 2 = 두 배 빨리 들킴)")]
        [Tooltip("웅크렸을 때.")]
        [Min(0f)] public float crouchedSpot = 1f;
        [Tooltip("가만히 있을 때.")]
        [Min(0f)] public float stillSpot = 1f;
        [Tooltip("큰 물건을 들었을 때.")]
        [Min(0f)] public float heavySpot = 1f;

        [Header("발소리가 들리는 거리")]
        [Tooltip("큰 물건을 들었을 때.")]
        [Min(0f)] public float heavyFootsteps = 1f;

        [Header("기준")]
        [Tooltip("이 무게(kg) 이상이면 큰 물건이다.")]
        [Min(0f)] public float heavyKg = 20f;
        [Tooltip("이보다(m/s) 느리면 가만히 있는 것이다.")]
        [Min(0f)] public float stillSpeed = 0.2f;
    }
}
