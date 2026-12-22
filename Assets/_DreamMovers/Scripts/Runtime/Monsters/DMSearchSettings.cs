using UnityEngine;

namespace DreamMovers
{
    /// <summary>Where and how long a monster looks for a doll it lost (<see cref="DMSearchPlanner"/>). Shared by monsters that search alike.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Search (수색)", fileName = "DMSearch_New")]
    public class DMSearchSettings : ScriptableObject
    {
        [Tooltip("마지막으로 본 자리에서 둘러보는 시간(초).")]
        [Min(0f)] public float firstSpotSeconds = 3f;
        [Tooltip("그다음 자리마다 둘러보는 시간(초).")]
        [Min(0f)] public float nextSpotSeconds = 1.5f;
        [Tooltip("인형이 가던 쪽으로 이만큼(m) 앞을 다음에 본다.")]
        [Min(0f)] public float ahead = 3f;
        [Tooltip("옆으로 이만큼(m) 떨어진 곳을 마지막에 본다.")]
        [Min(0f)] public float aside = 2.5f;
        [Tooltip("수색 전체가 이 시간(초)을 넘으면 그만둔다.")]
        [Min(1f)] public float maxSeconds = 12f;
        [Tooltip("돌아가는 길이 곧은 거리의 이 배(+1 m)보다 길면 그 자리는 뺀다.")]
        [Min(1f)] public float maxDetour = 2.5f;
        [Tooltip("이미 고른 자리와 이만큼(m) 안이면 뺀다.")]
        [Min(0f)] public float minSpacing = 1.2f;
    }
}
