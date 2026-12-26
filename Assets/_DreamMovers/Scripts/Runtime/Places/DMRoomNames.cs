using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>What the rooms of the dream are called on the screen. The level generator only knows its own names for them.</summary>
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
        }

        [Tooltip("새 방에 들어가면 이름이 이 시간(초) 동안 보인다. 0이면 보여 주지 않는다.")]
        [Range(0f, 10f)] public float seconds = 2.5f;
        [Tooltip("여기에 없는 곳(복도 등)은 이름이 없다.")]
        public List<Entry> names = new List<Entry>();

        /// <summary>In this player's language, or null for a room without a name.</summary>
        public string Of(string room)
        {
            foreach (Entry entry in names)
            {
                if (entry.room == room)
                {
                    return DMText.Of(entry.displayName);
                }
            }
            return null;
        }
    }
}
