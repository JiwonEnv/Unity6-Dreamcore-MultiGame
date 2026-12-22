using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>How the camera shakes: the most it moves, and how fast it calms down.</summary>
    [Serializable]
    public class DMShakeSettings
    {
        [Tooltip("가장 세게 흔들릴 때의 각도: 위아래, 좌우, 기울기.")]
        public Vector3 maxAngles = new Vector3(2.5f, 2.5f, 4f);
        [Tooltip("가장 세게 흔들릴 때 움직이는 거리(m).")]
        [Range(0f, 0.5f)] public float maxOffset = 0.05f;
        [Tooltip("흔들리는 빠르기.")]
        [Range(1f, 40f)] public float frequency = 14f;
        [Tooltip("1초에 줄어드는 흔들림 세기.")]
        [Range(0.05f, 5f)] public float decayPerSecond = 0.35f;
    }
}
