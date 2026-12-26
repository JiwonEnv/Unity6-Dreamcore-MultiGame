using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>What the monsters of a dream learn from the players (<see cref="DMLearning"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Learning (배우는 몬스터)", fileName = "DMLearning_New")]
    public class DMLearningSettings : ScriptableObject
    {
        [Tooltip("끄면 몬스터가 아무것도 배우지 않는다.")]
        public bool enabled = true;
        [Tooltip("켜면 다음 꿈에서도 기억한다. 방을 닫으면 잊는다.")]
        public bool keepsToNextDream;
        [Tooltip("배운 수법이 이만큼(초) 다시 안 통하면 한 단계 잊는다. 0이면 꿈이 끝날 때까지 잊지 않는다.")]
        [Min(0f)] public float forgetSeconds = 180f;
        [Tooltip("켜면 배운 수법마다 몬스터가 걸치는 것(솜 조끼, 열쇠, 외알 안경 등)이 보인다. 보기만 달라진다.")]
        public bool showsOnBody = true;
        [Tooltip("무엇을 배울 때마다 나는 소리.")]
        public DMSoundCue sound = DMSoundCue.MonsterLearned;
        [Tooltip("정도(amount)의 뜻\nHiding: 놓친 뒤 이 거리(m) 안의 서랍장을 하나 열어 본다\nSneaking: 웅크린 인형을 알아채는 빠르기의 배수\nDecoy: 미끼에 한 번 속은 뒤 이 시간(초) 동안 다른 미끼에는 고개만 돌린다\nStriking: 다시 비틀거리기까지 걸리는 시간의 배수\nLosing: 이 시간(초)마다 자주 놓친 곳에 가 본다")]
        public List<DMLesson> lessons = new List<DMLesson>();

        /// <summary>Null when it is not to be learned.</summary>
        public DMLesson Of(DMTrick trick) => enabled ? lessons.Find(l => l.trick == trick && l.enabled) : null;
    }
}
