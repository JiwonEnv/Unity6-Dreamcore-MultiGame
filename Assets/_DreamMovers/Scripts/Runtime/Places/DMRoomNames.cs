using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>What the rooms of the dream are called on the screen, and what is special about some. The level generator only knows its own names for them.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Room Names (방 이름)", fileName = "DMRoomNames_New")]
    public class DMRoomNames : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            [Tooltip("맵 생성기에 적힌 이름. 테마가 있는 방은 테마 이름(Themes), 없는 방은 방 이름(Modules).")]
            public string room;
            [Tooltip("화면에 보이는 이름.")]
            public string displayName;
            [Tooltip("이름 아래에 적히는 이 방의 특징. 비우면 이름만 보인다.")]
            public string note;
            [Tooltip("이 방에서 물건이 부딪히는 소리가 퍼지는 거리의 배수. 0이나 1이면 다른 곳과 같다.")]
            [Range(0f, 3f)] public float bumpNoise;
        }

        [Tooltip("새 방에 들어가면 이름이 이 시간(초) 동안 보인다. 0이면 보여 주지 않는다.")]
        [Range(0f, 10f)] public float seconds = 2.5f;
        [Tooltip("여기에 없는 곳(복도 등)은 이름이 없다.")]
        public List<Entry> names = new List<Entry>();

        /// <summary>In this player's language, or null for a room without a name.</summary>
        public string Of(string room) => TryGet(room, out Entry entry) ? DMText.Of(entry.displayName) : null;

        /// <summary>What is special about it, or null.</summary>
        public string NoteOf(string room) => TryGet(room, out Entry entry) && !string.IsNullOrEmpty(entry.note) ? DMText.Of(entry.note) : null;

        public float BumpNoiseOf(string room) => TryGet(room, out Entry entry) && entry.bumpNoise > 0f ? entry.bumpNoise : 1f;

        bool TryGet(string room, out Entry found)
        {
            foreach (Entry entry in names)
            {
                if (entry.room == room)
                {
                    found = entry;
                    return true;
                }
            }
            found = default;
            return false;
        }
    }
}
