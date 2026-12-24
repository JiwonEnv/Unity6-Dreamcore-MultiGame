using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>One simple shape of a weapon, until its real model is in. Z points where it strikes.</summary>
    [Serializable]
    public struct DMWeaponPiece
    {
        public string name;
        public DMShape shape;
        [Tooltip("손잡이를 기준으로 한 위치(m).")]
        public Vector3 position;
        [Tooltip("전체 크기(m).")]
        public Vector3 size;
        public Vector3 euler;
        public Color color;
    }
}
