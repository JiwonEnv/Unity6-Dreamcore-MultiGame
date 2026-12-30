using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// How the map looks and what it tells, the same for everything that shows it. The place under it is a
    /// <see cref="DMMapGround"/> of the scene; which places are known is a <see cref="DMMapReveal"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Map/Settings (지도)", fileName = "DMMap_New")]
    public class DMMapSettings : ScriptableObject
    {
        [Header("보는 방식")]
        [Tooltip("켜면 지도가 돌아서 내가 보는 쪽이 늘 위다. 끄면 북쪽이 위에 고정되고 내 화살표가 돈다.")]
        public bool turnsWithMe;
        [Tooltip("화면에 들어오는 폭(m). 내 자리가 가운데다. 0이면 언제나 지도 전체.")]
        [Min(0f)] public float viewMeters;
        [Tooltip("펼치고 있는 동안 표시를 1초에 몇 번 새로 옮길지.")]
        [Range(1f, 30f)] public float refreshesPerSecond = 10f;

        [Header("밝혀지는 규칙")]
        [Tooltip("지도에 무엇이 보이는지 정하는 부품. 비우면 처음부터 모두 보인다.")]
        public DMMapReveal reveal;

        [Header("표시")]
        public DMMapSign me = new DMMapSign { points = 3, waist = 0.5f, size = 0.055f, stretch = 1.35f, color = new Color(1f, 0.45f, 0.4f) };
        public DMMapSign friend = new DMMapSign { points = 3, waist = 0.5f, size = 0.05f, stretch = 1.35f, color = new Color(0.45f, 0.85f, 0.55f) };
        [Tooltip("잡혀서 솜뭉치가 된 친구.")]
        public DMMapSign caught = new DMMapSign { points = 12, size = 0.04f, color = new Color(0.95f, 0.95f, 0.95f) };
        [Tooltip("물건을 내려놓고 나가는 오르골.")]
        public DMMapSign wayOut = new DMMapSign { points = 4, waist = 0.72f, size = 0.06f, color = new Color(0.8f, 0.6f, 1f) };
        [Tooltip("친구가 가리킨 곳.")]
        public DMMapSign pointed = new DMMapSign { points = 8, waist = 0.4f, size = 0.05f, color = Color.white };
        [Tooltip("몬스터. 켜면 지도로 피해 다닐 수 있어 훨씬 쉬워진다.")]
        public DMMapSign monster = new DMMapSign { shown = false, points = 5, waist = 0.6f, size = 0.05f, color = new Color(0.8f, 0.1f, 0.15f) };
        [Tooltip("골동품. 값의 등급(값 에셋의 등급 목록)과 같은 순서다. 색은 등급의 색을 쓴다.")]
        public List<DMMapSign> items = new List<DMMapSign>
        {
            new DMMapSign { points = 10, size = 0.022f },
            new DMMapSign { points = 4, waist = 0.71f, size = 0.034f },
            new DMMapSign { points = 5, waist = 0.5f, size = 0.05f }
        };
        [Tooltip("할 일로 찾는 골동품은 테두리가 이 색이다.")]
        public Color wantedEdge = new Color(1f, 0.35f, 0.3f);
        public Color edge = new Color(0.12f, 0.09f, 0.14f);

        [Header("맵 생성기가 만든 집을 그리는 색")]
        [Tooltip("1m를 몇 점으로 그릴지.")]
        [Range(4f, 24f)] public float pixelsPerMeter = 12f;
        public Color paper = new Color(0.2f, 0.16f, 0.24f);
        public Color room = new Color(0.86f, 0.78f, 0.66f);
        public Color corridor = new Color(0.68f, 0.61f, 0.55f);
        [Tooltip("방 바닥의 색을 얼마나 섞을지. 방마다 구별된다.")]
        [Range(0f, 1f)] public float roomTint = 0.35f;
        public Color furniture = new Color(0.56f, 0.47f, 0.42f);
        public Color wall = new Color(0.27f, 0.2f, 0.26f);

        [Header("글자와 재질")]
        [Tooltip("방 이름을 적는다.")]
        public bool showsNames = true;
        [Tooltip("이름의 높이. 지도 화면 폭에 대한 크기.")]
        [Range(0.01f, 0.08f)] public float nameSize = 0.026f;
        public Color nameColor = new Color(0.2f, 0.14f, 0.2f);
        public Font font;
        public Material nameMaterial;
        [Tooltip("그림과 표시를 그리는 재질. 어두운 방에서도 보인다.")]
        public Material material;

        /// <summary>For an antique of this grade; the last one for any higher.</summary>
        public DMMapSign SignOf(int grade) => items[Mathf.Clamp(grade, 0, items.Count - 1)];
    }
}
