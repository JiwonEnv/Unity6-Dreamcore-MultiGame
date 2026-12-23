using System.Collections.Generic;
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
        [Min(0f)] public float nextSpotSeconds = 2.2f;
        [Tooltip("그다음에 볼 자리들. x: 옆으로(m), y: 인형이 가던 쪽으로(m). 옆은 매번 좌우가 바뀔 수 있다.")]
        public List<Vector2> nextSpots = new List<Vector2> { new Vector2(0f, 3f), new Vector2(1f, 6f), new Vector2(2.5f, 2f), new Vector2(-2.5f, 2f) };
        [Tooltip("벽 때문에 볼 자리가 이보다 적으면 마지막 자리 둘레에서 더 찾는다.")]
        [Min(1)] public int minSpots = 4;
        [Tooltip("그때 마지막 자리에서 떨어진 거리(m).")]
        [Min(0f)] public float aroundRadius = 3f;
        [Tooltip("수색 전체가 이 시간(초)을 넘으면 그만둔다.")]
        [Min(1f)] public float maxSeconds = 25f;
        [Tooltip("돌아가는 길이 곧은 거리의 이 배(+1 m)보다 길면 그 자리는 뺀다.")]
        [Min(1f)] public float maxDetour = 2.5f;
        [Tooltip("이미 고른 자리와 이만큼(m) 안이면 뺀다.")]
        [Min(0f)] public float minSpacing = 1.2f;
    }
}
