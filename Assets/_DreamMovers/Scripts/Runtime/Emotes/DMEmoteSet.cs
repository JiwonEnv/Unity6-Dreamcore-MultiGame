using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The emotes on the wheel, clockwise from the top.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Doll/Emote Set (몸짓 바퀴)", fileName = "DMEmoteSet_New")]
    public class DMEmoteSet : ScriptableObject
    {
        [Tooltip("바퀴의 칸. 맨 위부터 시계 방향이다. 비워 둔 칸은 고를 수 없다.")]
        public List<DMEmote> emotes = new List<DMEmote>();

        [Header("내 몸짓 보기")]
        public DMEmoteViewSettings view = new DMEmoteViewSettings();

        /// <summary>What is in this slot, or null: an empty slot, or none.</summary>
        public DMEmote At(int slot) => slot >= 0 && slot < emotes.Count ? emotes[slot] : null;
    }
}
