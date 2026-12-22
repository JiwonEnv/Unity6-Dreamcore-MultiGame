using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>One simple shape of a costume or a hat, until the real models are in.</summary>
    [Serializable]
    public struct DMLookPiece
    {
        public enum Paint : byte
        {
            /// <summary>The clothes color the player picked.</summary>
            Clothes,
            /// <summary>The second color of that set.</summary>
            Trim,
            /// <summary>Always <see cref="ownColor"/>.</summary>
            Own
        }

        public string name;
        public DMShape shape;
        [Tooltip("켜면 몸통에, 끄면 머리에 붙는다.")]
        public bool onBody;
        [Tooltip("머리(지름 1)나 몸통(높이 2)을 기준으로 한 위치와 크기.")]
        public Vector3 position;
        public Vector3 size;
        public Vector3 euler;
        [Tooltip("무슨 색으로 칠할지: 고른 옷 색, 그 짝 색, 정해진 색.")]
        public Paint paint;
        public Color ownColor;
    }
}
