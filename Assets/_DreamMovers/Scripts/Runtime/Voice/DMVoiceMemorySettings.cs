using UnityEngine;

namespace DreamMovers
{
    /// <summary>What the host keeps of the voices, for monsters that speak with them (<see cref="DMVoiceKeeper"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Voice Memory (목소리 흉내에 쓸 말)", fileName = "DMVoiceMemory_New")]
    public class DMVoiceMemorySettings : ScriptableObject
    {
        [Tooltip("끄면 아무 목소리도 모으지 않고, 어떤 몬스터도 흉내 내지 않는다. 방을 만들 때의 선택도 사라진다.")]
        public bool enabled = true;
        [Tooltip("이만큼(초) 말이 없으면 한마디가 끝난 것으로 본다.")]
        [Range(0.1f, 2f)] public float pauseSeconds = 0.5f;
        [Tooltip("이보다 짧은 말(초)은 버린다.")]
        [Min(0f)] public float shortest = 0.7f;
        [Tooltip("한마디를 이 길이(초)에서 자른다.")]
        [Range(0.5f, 8f)] public float longest = 3f;
        [Tooltip("한 사람의 말을 이만큼만 기억한다. 넘으면 오래된 것부터 지운다.")]
        [Range(1, 20)] public int eachPerson = 6;
        [Tooltip("이보다 작은 소리는 말이 아닌 것으로 보고 버린다.")]
        [Range(0f, 0.2f)] public float quietest = 0.015f;
        [Tooltip("말한 때의 상황을 적을 때, 친구나 몬스터가 이 거리(m) 안에 있으면 곁에 있는 것으로 본다.")]
        [Min(0f)] public float closeMeters = 10f;
        [Tooltip("친구가 말을 마친 뒤 이 시간(초) 안에 시작한 말은 대답으로 적어 둔다.")]
        [Range(0f, 5f)] public float answerWithin = 2.5f;
        [Tooltip("이보다 짧은 말(초)을 먼저 쓴다. \"어\", \"여기\"처럼 짧을수록 가짜인 것을 알아채기 어렵다.")]
        [Range(0.5f, 8f)] public float believable = 1.6f;
    }
}
