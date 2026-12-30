using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>One kind of sign on the map: a star or a polygon with an edge, so that it is known by its shape as well as its colour.</summary>
    [Serializable]
    public class DMMapSign
    {
        [Tooltip("끄면 지도에 보이지 않는다.")]
        public bool shown = true;
        [Tooltip("뾰족한 끝의 개수.")]
        [Range(3, 12)] public int points = 6;
        [Tooltip("끝과 끝 사이가 들어간 정도. 1이면 둥글고, 작을수록 별 모양이다.")]
        [Range(0.2f, 1f)] public float waist = 1f;
        [Tooltip("지도 화면 폭에 대한 크기.")]
        [Range(0.005f, 0.2f)] public float size = 0.03f;
        [Tooltip("위아래로 늘인 정도. 화살표처럼 방향이 있는 것에 쓴다.")]
        [Range(0.5f, 2.5f)] public float stretch = 1f;
        public Color color = Color.white;
    }
}
