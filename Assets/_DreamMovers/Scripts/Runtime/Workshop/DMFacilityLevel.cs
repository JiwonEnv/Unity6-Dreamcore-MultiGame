using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>One repair step of a facility.</summary>
    [Serializable]
    public class DMFacilityLevel
    {
        [Tooltip("이 단계를 갖추는 값.")]
        [Min(0)] public int cost = 1000;
        [Tooltip("갖추면 무엇이 좋아지는지 (화면에 나오는 말).")]
        public string unlocks = "";
    }
}
