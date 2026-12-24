using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>A cosmetic lies in dreams, wrapped up, to be carried out (<see cref="DMCosmeticPickup"/>).</summary>
    [Serializable]
    public class DMDreamFind
    {
        [Tooltip("켜면 꿈속에 꾸러미로 떨어져 있을 수 있다.")]
        public bool on;
        [Tooltip("이 의뢰의 꿈에서만 나온다. 비워 두면 어느 꿈에서나.")]
        public List<DMQuestData> quests = new List<DMQuestData>();
        [Tooltip("꿈 한 번에 나올 확률.")]
        [Range(0f, 1f)] public float chance = 0.15f;

        public bool IsIn(DMQuestData quest) => on && (quests.Count == 0 || quests.Contains(quest));
    }
}
