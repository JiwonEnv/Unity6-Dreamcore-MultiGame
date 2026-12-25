using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>How a monster's whole body stands in one phase of an ability; <see cref="DMMonsterPose"/> eases into it.</summary>
    [Serializable]
    public struct DMAbilityPose
    {
        [Tooltip("앞으로 숙이는 각도. 음수면 뒤로 젖힌다(앞발 들기).")]
        [Range(-60f, 60f)] public float lean;
        [Tooltip("몸이 뜨는 높이(m).")]
        [Range(-0.5f, 1f)] public float lift;
        [Tooltip("떨거나 들썩이는 각도.")]
        [Range(0f, 20f)] public float shake;
        [Tooltip("1초에 몇 번 들썩이는지.")]
        [Range(0f, 15f)] public float shakesPerSecond;
    }
}
