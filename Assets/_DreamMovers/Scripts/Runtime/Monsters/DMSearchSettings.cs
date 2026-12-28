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

        [Tooltip("찾는 중에 무언가 언뜻 보이면(알아채기의 '의심'만큼) 멈춰서 이 시간(초) 동안 바라본 뒤 다가간다. 사라지면 이만큼 더 바라보다가 거기서부터 다시 찾는다. 0이면 본체만체 지나간다.")]
        [Min(0f)] public float lookAgainSeconds = 0.6f;

        [Header("어디로 갔을지 짐작하기 (눈이 있는 몬스터만)")]
        [Tooltip("켜면 위의 정해진 자리 대신, 놓친 인형이 갔을 만한 곳을 스스로 짐작해서 가 본다. 눈으로 보고 빈 곳은 다시 가지 않는다. 진짜 위치는 모른다.")]
        public bool guesses;
        [Tooltip("마지막으로 본 자리에서 걸어서 이만큼(m)까지 짐작한다.")]
        [Range(3f, 20f)] public float guessRadius = 10f;
        [Tooltip("짐작하는 칸의 크기(m). 작을수록 꼼꼼하고 무겁다.")]
        [Range(0.4f, 2f)] public float guessCell = 0.8f;
        [Tooltip("인형이 안 보이는 동안 이 빠르기(m/s)로 갔다고 친다.")]
        [Min(0f)] public float guessSpeed = 3f;
        [Tooltip("인형이 가던 쪽의 반대쪽은 이만큼(0~1)만 의심한다. 1이면 사방이 같다.")]
        [Range(0f, 1f)] public float guessBehind = 0.25f;
        [Tooltip("시간이 지나며 의심이 옆 칸으로 번지는 빠르기(1초에 이만큼). 0이면 인형이 한곳에 가만히 있다고 믿는다.")]
        [Range(0f, 3f)] public float guessSpread = 0.4f;
        [Tooltip("본 곳을 비었다고 믿는 빠르기. 시야의 알아채는 빠르기에 곱한다. 웅크리고 가만히 있는 인형을 알아채는 정도(0.5쯤)보다 크면 눈앞에 두고도 지나친다.")]
        [Range(0.05f, 5f)] public float guessSure = 0.5f;
        [Tooltip("작을수록 가까운 곳부터 본다. 클수록 멀어도 그럴듯한 곳부터 간다.")]
        [Range(0.5f, 20f)] public float guessNear = 4f;
        [Tooltip("이만큼 자리를 둘러보면 그만둔다.")]
        [Min(1)] public int guessLooks = 7;
    }
}
