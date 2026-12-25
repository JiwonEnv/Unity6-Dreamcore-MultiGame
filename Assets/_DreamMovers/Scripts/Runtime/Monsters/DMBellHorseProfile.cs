using UnityEngine;

namespace DreamMovers
{
    /// <summary>What only the bell horse does (<see cref="DMBellHorse"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Bell Horse Profile (종 달린 말)", fileName = "DMMonster_NewBellHorse")]
    public class DMBellHorseProfile : DMMonsterProfile
    {
        [Header("움직이기")]
        [Min(0f)] public float returnSpeed = 1.7f;
        [Tooltip("작은 소리 쪽으로 고개를 돌리는 속도(도/초).")]
        [Min(0f)] public float turnSpeed = 240f;
        [Tooltip("소리 난 곳에서 둘러보는 시간(초).")]
        [Min(0f)] public float searchSeconds = 3f;
        [Tooltip("작은 소리 쪽으로 고개를 돌리고 서 있는 시간(초).")]
        [Min(0f)] public float alertSeconds = 2.5f;
    }
}
