using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>How the music box takes an item in, and how it shows that letting go would count. Looks only; set in <see cref="DMMomentLooks"/>.</summary>
    [Serializable]
    public class DMDeliveryLook
    {
        [Tooltip("물건이 오르골 속으로 들어가는 시간(초). 0이면 바로 사라진다.")]
        [Range(0f, 1.5f)] public float seconds = 0.4f;
        [Tooltip("들어가기 전에 떠오르는 높이(m).")]
        [Range(0f, 1f)] public float hop = 0.3f;
        [Tooltip("들어가는 동안 도는 바퀴 수.")]
        [Range(0f, 2f)] public float turns = 0.5f;
        [Tooltip("놓으면 납품될 때 오르골 바닥의 색.")]
        public Color ready = new Color(1f, 0.9f, 0.55f);
        [Tooltip("오르골 바닥의 색이 바뀌는 시간(초).")]
        [Range(0.01f, 1f)] public float readySeconds = 0.15f;
        [Tooltip("놓으면 납품될 때 바닥이 커지는 정도. 1이면 그대로다.")]
        [Range(1f, 1.3f)] public float readySize = 1.06f;
    }
}
