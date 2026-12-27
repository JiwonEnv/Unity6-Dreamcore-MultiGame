using UnityEngine;

namespace DreamMovers
{
    /// <summary>The one dark room of the bright mansion: a roof keeps the sun out and candles burn on the walls (GDD 6.3).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Dark Room (어두운 방)", fileName = "DMDarkRoom_New")]
    public class DMDarkRoomSettings : ScriptableObject
    {
        [Tooltip("어두워질 방. 맵 생성기에 적힌 이름(방 이름 목록과 같은 이름).")]
        public string room = "Chapel";
        [Tooltip("지붕을 덮는 높이(m). 벽의 높이와 같게.")]
        [Min(2f)] public float roofHeight = 4f;
        public Color roofColor = new Color(0.2f, 0.18f, 0.25f);

        [Header("촛불")]
        [Tooltip("벽 하나에 거는 촛불의 수. 0이면 없다. 문이 있는 자리에는 걸지 않는다.")]
        [Range(0, 4)] public int candlesPerWall = 2;
        [Tooltip("촛불의 높이(m).")]
        [Min(0.5f)] public float candleHeight = 1.9f;
        [ColorUsage(false)] public Color light = new Color(1f, 0.72f, 0.4f);
        [Tooltip("촛불의 밝기. 밝은 곳에 선 인형은 집사 눈에 더 잘 띈다.")]
        [Min(0f)] public float intensity = 5f;
        [Tooltip("촛불이 닿는 거리(m).")]
        [Min(0.5f)] public float range = 4.5f;
    }
}
