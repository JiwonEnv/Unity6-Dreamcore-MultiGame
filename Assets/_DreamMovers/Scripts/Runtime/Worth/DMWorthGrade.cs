using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>One step of how precious an antique is.</summary>
    [Serializable]
    public class DMWorthGrade
    {
        [Tooltip("등급의 이름 (예: 귀함).")]
        public string name;
        [Tooltip("물건을 보고 드는 느낌 (예: 귀해 보인다). 꿈에서 '등급의 느낌만' 보일 때 쓴다.")]
        public string looks;
        [Tooltip("온전할 때 값이 이만큼부터 이 등급이다.")]
        [Min(0)] public int from;
        [Tooltip("지도 같은 화면에서 이 등급의 색.")]
        public Color color = Color.white;
    }
}
