using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Short words somebody left on the walls of the dream (GDD 2.3): never an explanation, never a rule.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Wall Words (벽의 낙서)", fileName = "DMWallWords_New")]
    public class DMWallWordsSettings : ScriptableObject
    {
        [Tooltip("이 가운데에서 꿈마다 몇 개를 뽑는다. 줄을 바꾸면 벽에서도 줄이 바뀐다.")]
        [Multiline(2)] public List<string> words = new List<string>();
        [Tooltip("한 꿈에 보이는 수. 방 하나에 하나까지다. 0이면 없다.")]
        [Range(0, 8)] public int perDream = 3;

        [Header("모양")]
        [Tooltip("글자의 높이(m).")]
        [Range(0.05f, 0.6f)] public float letterHeight = 0.2f;
        [Tooltip("바닥에서의 높이(m). 아이가 쓴 것처럼 낮다.")]
        [Min(0.3f)] public float height = 1.3f;
        [Tooltip("비뚤어진 정도(도).")]
        [Range(0f, 20f)] public float tilt = 5f;
        [Tooltip("크레파스 색. 이 가운데 하나를 쓴다.")]
        public List<Color> colors = new List<Color>();
        public Font font;
        [Tooltip("앞의 물건에 가려지는 글자 재질.")]
        public Material material;
    }
}
