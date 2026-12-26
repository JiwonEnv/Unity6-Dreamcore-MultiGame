using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The short things to say on the wheel, clockwise from the top, and how they are shown.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Phrase Set (빠른 말)", fileName = "DMPhraseSet_New")]
    public class DMPhraseSet : ScriptableObject
    {
        [Tooltip("바퀴의 칸. 맨 위부터 시계 방향이다. 짧을수록 좋다. 모두 비우면 빠른 말이 없어진다.")]
        public List<string> phrases = new List<string>();

        [Header("보이고 들리는 것")]
        [Tooltip("말이 떠 있는 시간(초).")]
        [Min(0.5f)] public float seconds = 4f;
        [Tooltip("다시 말할 수 있을 때까지(초).")]
        [Min(0f)] public float cooldown = 1f;
        [Tooltip("소리는 말한 사람이 있는 곳에서 나고 플레이어에게만 들린다. 몬스터는 듣지 못한다.")]
        public DMSoundCue sound = DMSoundCue.Point;

        /// <summary>In this player's language, or null for an empty slot.</summary>
        public string At(int slot) => slot >= 0 && slot < phrases.Count && !string.IsNullOrEmpty(phrases[slot]) ? DMText.Of(phrases[slot]) : null;
    }
}
