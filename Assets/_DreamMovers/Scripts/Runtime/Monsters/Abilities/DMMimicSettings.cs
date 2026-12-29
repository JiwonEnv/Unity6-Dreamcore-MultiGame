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

        [Tooltip("듣는 사람이 말을 마치면 이 확률로 대답하듯 바로 말한다. 0이면 대답하지 않는다.")]
        [Range(0f, 1f)] public float answerChance = 0.8f;
        [Tooltip("듣는 사람이 말하기를 이만큼(초)까지 기다렸다가, 조용하면 먼저 말을 건다.")]
        [Min(0f)] public float waitForWords = 20f;

        [Header("누구에게")]
        [Tooltip("가장 가까운 인형이 이보다 가까우면(m) 말하지 않는다. 눈앞에서 말하면 바로 들통난다.")]
        [Min(0f)] public float nearest = 5f;
        [Tooltip("가장 가까운 인형이 이보다 멀면(m) 말하지 않는다. 들을 사람이 없다.")]
        [Min(0f)] public float farthest = 16f;

        [Tooltip("듣는 사람이 몬스터를 보고 있으면 말하지 않는다. 모퉁이 너머에서만 들려야 믿는다.")]
        public bool onlyUnseen = true;
        [Tooltip("듣는 사람이 바라보는 쪽에서 이 각도(도) 안에 있고 벽에 가리지 않으면 보고 있는 것이다.")]
        [Range(10f, 180f)] public float seenWithin = 60f;
        [Tooltip("흉내 내는 사람이 듣는 사람과 이보다 가까우면(m) 말하지 않는다. 옆에 있는 친구의 목소리가 멀리서 들리면 바로 들통난다.")]
        [Min(0f)] public float apart = 8f;
        [Tooltip("흉내 내는 사람이 이 시간(초) 안에 진짜로 말했으면 말하지 않는다. 같은 목소리가 겹치지 않게.")]
        [Min(0f)] public float afterTheRealOne = 3f;

        [Header("말한 뒤")]
        [Tooltip("말하는 동안과 그 뒤 이만큼(초), 소리 난 곳에 서서 듣는 사람 쪽을 본다. 찾아온 사람과 마주친다. 0이면 가던 길을 간다.")]
        [Min(0f)] public float lurkSeconds = 5f;

        [Header("무슨 말을")]
        [Tooltip("이 확률로, 듣는 사람과 비슷한 상황(혼자, 물건을 든 채, 쫓기는 중)에서 했던 말을 고른다. 나머지는 아무 말이나. 0이면 늘 아무 말, 1이면 늘 비슷한 말.")]
        [Range(0f, 1f)] public float fitting = 0.7f;
    }
}
