using UnityEngine;

namespace DreamMovers
{
    /// <summary>How a monster notices that things were moved (<see cref="DMTraceMemory"/>). None in its profile: it never does.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Traces (옮긴 물건 알아채기)", fileName = "DMTraces_New")]
    public class DMTraceSettings : ScriptableObject
    {
        [Tooltip("물건이 기억하던 자리에서 이 거리(m)보다 멀리 있으면 이상하게 여긴다.")]
        [Min(0.1f)] public float movedDistance = 2f;
        [Tooltip("이 거리(m) 안에 보이는 물건만 살핀다.")]
        [Min(0.1f)] public float range = 7f;
        [Tooltip("물건을 살피는 간격(초).")]
        [Min(0.05f)] public float lookInterval = 0.4f;
        [Tooltip("한 번 이상하게 여긴 뒤 다시 물건을 살피기까지의 시간(초). 작을수록 자주 온다.")]
        [Min(0f)] public float restSeconds = 40f;
        [Tooltip("살피러 간 자리에서 이 거리(m) 안의 물건은 모두 새 자리로 외운다.")]
        [Min(0f)] public float learnRadius = 4f;
    }
}
