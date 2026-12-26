using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>One shake of the gamepad: how strong each of its two motors starts, and how long until it has died away.</summary>
    [Serializable]
    public struct DMRumble
    {
        [Tooltip("묵직하게 떠는 모터의 세기. 0이면 떨지 않고 1이 가장 세다.")]
        [Range(0f, 1f)] public float low;
        [Tooltip("잘게 떠는 모터의 세기. 0이면 떨지 않고 1이 가장 세다.")]
        [Range(0f, 1f)] public float high;
        [Tooltip("떨림이 잦아들어 멈출 때까지의 시간(초).")]
        [Range(0f, 1f)] public float seconds;
    }
}
