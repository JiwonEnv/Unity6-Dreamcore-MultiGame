using System;
using UnityEngine;

namespace DreamMovers
{
    [Flags]
    public enum DMCleaningToolKind
    {
        None = 0,
        Mop = 1
    }

    /// <summary>Appearance and cleaning rules for a stain.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Cleaning/Stain Type (얼룩 종류)", fileName = "DMStainType_New")]
    public class DMStainType : ScriptableObject
    {
        [Tooltip("표시 이름")]
        public string displayName = "얼룩";
        [Tooltip("색")]
        public Color color = Color.black;
        [Tooltip("??? ?? ??")]
        public Material decalMaterial;
        [Tooltip("기본 지름 (m)"), Min(0.01f)]
        public float diameter = 0.6f;
        [Tooltip("지름 무작위 폭 (m)"), Min(0f)]
        public float diameterVariation = 0.1f;
        [Tooltip("얼룩 양 배율"), Min(0.01f)]
        public float toughness = 1f;
        [Tooltip("뽑힐 가중치"), Min(0f)]
        public float spawnWeight = 1f;
        [Tooltip("닦을 수 있는 도구")]
        public DMCleaningToolKind allowedTools = DMCleaningToolKind.Mop;
    }
}
