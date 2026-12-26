using UnityEngine;

namespace DreamMovers
{
    /// <summary>Speaking with a player's voice (<see cref="DMMimicAbility"/>). What is kept of the voices: <see cref="DMVoiceMemorySettings"/>.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Ability: Mimic (목소리 흉내)", fileName = "DMAbility_NewMimic")]
    public class DMMimicSettings : DMAbilitySettings
    {
        [Header("언제")]
        [Tooltip("쉬는 시간에 더해지는 시간(초), 0부터 이만큼 사이에서 그때마다. 언제 말할지 알 수 없게.")]
        [Min(0f)] public float cooldownSpread = 60f;
        [Tooltip("한 꿈에서 이만큼만 말한다.")]
        [Min(0)] public int timesPerDream = 5;

        [Header("누구에게")]
        [Tooltip("가장 가까운 인형이 이보다 가까우면(m) 말하지 않는다. 눈앞에서 말하면 바로 들통난다.")]
        [Min(0f)] public float nearest = 5f;
        [Tooltip("가장 가까운 인형이 이보다 멀면(m) 말하지 않는다. 들을 사람이 없다.")]
        [Min(0f)] public float farthest = 16f;

        [Header("무슨 말을")]
        [Tooltip("이 확률로, 듣는 사람과 비슷한 상황(혼자, 물건을 든 채, 쫓기는 중)에서 했던 말을 고른다. 나머지는 아무 말이나. 0이면 늘 아무 말, 1이면 늘 비슷한 말.")]
        [Range(0f, 1f)] public float fitting = 0.7f;
    }
}
