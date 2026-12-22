using UnityEngine;

namespace DreamMovers
{
    /// <summary>How fast a monster makes up its mind about a doll it senses, and how long it remembers. Shared by monsters that are equally sharp.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Awareness (알아채기)", fileName = "DMAwareness_New")]
    public class DMAwarenessSettings : ScriptableObject
    {
        [Tooltip("가장 잘 보이는 곳에 이만큼(초) 있으면 들킨다. 가까우면 더 빠르다.")]
        [Min(0.01f)] public float spotSeconds = 0.6f;
        [Tooltip("안 보이면 1초에 이만큼(초)씩 잊는다.")]
        [Min(0f)] public float forgetPerSecond = 0.5f;
        [Tooltip("추격 중 이 시간(초) 동안 못 보면 놓친다. 막혀서 서 있을 때도 이만큼 기다렸다가 포기한다.")]
        [Min(0f)] public float loseSightSeconds = 3f;
        [Tooltip("보이지만 갈 수 없어 포기한 자리: 이 거리(m) 안의 인형을 잠시 모른 척한다.")]
        [Min(0f)] public float unreachableRadius = 1f;
        [Tooltip("포기한 자리를 모른 척하는 시간(초).")]
        [Min(0f)] public float unreachableSeconds = 10f;
        [Tooltip("둘러보는 간격(초). 0이면 매 프레임. 몬스터가 많아져 무거우면 0.1쯤으로 올린다.")]
        [Range(0f, 0.5f)] public float lookInterval;
    }
}
