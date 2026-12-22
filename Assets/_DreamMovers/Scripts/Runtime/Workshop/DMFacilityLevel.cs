using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>One repair step of a facility.</summary>
    [Serializable]
    public class DMFacilityLevel
    {
        [Tooltip("이 단계까지 고치는 값.")]
        [Min(0)] public int cost = 1000;
        [Tooltip("고치면 무엇이 좋아지는지 (화면에 나오는 말).")]
        public string unlocks = "";
    }
}
