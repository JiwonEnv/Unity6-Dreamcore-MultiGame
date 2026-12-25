using UnityEngine;

namespace DreamMovers
{
    /// <summary>How a monster walks and stands (<see cref="DMMonsterGait"/>). Looks and footsteps only: how fast it goes is in its profile.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Gait (걸음새)", fileName = "DMGait_New")]
    public class DMGaitSettings : ScriptableObject
    {
        [Header("걷기")]
        [Tooltip("한 걸음의 길이(m). 발소리도 여기에 맞춰 난다.")]
        [Min(0.1f)] public float stride = 0.8f;
        [Tooltip("다리가 앞뒤로 벌어지는 각도.")]
        [Range(0f, 60f)] public float legSwing = 26f;
        [Tooltip("이 속도(m/s)부터 다리를 끝까지 벌린다. 느리면 덜 벌린다.")]
        [Min(0.1f)] public float fullSwingSpeed = 1.4f;
        [Tooltip("걸음마다 몸이 들썩이는 높이(m).")]
        [Range(0f, 0.3f)] public float bob = 0.03f;
        [Tooltip("1 m/s마다 앞으로 숙이는 각도.")]
        [Range(0f, 10f)] public float leanPerSpeed = 1f;
        [Range(0f, 20f)] public float maxLean = 4f;

        [Header("서 있기")]
        [Tooltip("숨 쉴 때 몸이 오르내리는 높이(m).")]
        [Range(0f, 0.1f)] public float breath = 0.01f;
        [Tooltip("숨 한 번에 걸리는 시간(초).")]
        [Min(0.2f)] public float breathSeconds = 3.5f;
    }
}
