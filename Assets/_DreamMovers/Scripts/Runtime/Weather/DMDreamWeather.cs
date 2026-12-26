using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// One way a dream can be different from the last (fog, night, light as a feather): what it looks like and which numbers of the
    /// round it bends. 1 leaves a number as it is. Which dream gets which: <see cref="DMDreamWeatherSet"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Weather/Dream Weather (꿈의 날씨)", fileName = "DMWeather_New")]
    public class DMDreamWeather : ScriptableObject
    {
        [Header("보이는 말")]
        public string displayName = "";
        [Tooltip("무엇이 달라지는지 한 줄. 의뢰 게시판과 꿈속 할 일 위에 나온다.")]
        public string effect = "";

        [Header("뽑기와 보수")]
        [Tooltip("다른 날씨에 견주어 얼마나 자주 나오는지.")]
        [Min(0f)] public float weight = 1f;
        [Tooltip("의뢰 보수에 더 얹어 주는 비율(%).")]
        [Range(0, 200)] public int extraReward;

        [Header("모습")]
        [Tooltip("해와 둘레 빛에 곱하는 색.")]
        public Color light = Color.white;
        [Tooltip("해의 세기. 집사의 눈도 실제 밝기를 따라가니, 어두우면 늦게 알아챈다.")]
        [Range(0f, 2f)] public float sun = 1f;
        [Tooltip("그늘까지 밝히는 둘레 빛의 세기.")]
        [Range(0f, 2f)] public float ambient = 1f;
        [Tooltip("켜면 하늘 그림 대신 아래 색 하나로 칠한다.")]
        public bool plainSky;
        [Tooltip("하늘과 안개의 색.")]
        public Color skyColor = new Color(0.8f, 0.78f, 0.86f);
        public bool fog;
        [Tooltip("안개가 시작되는 거리와, 다 가려지는 거리(m).")]
        public Vector2 fogMeters = new Vector2(2f, 16f);

        [Header("규칙")]
        [Tooltip("몬스터가 보는 거리. 0.6이면 6m 앞이 10m 앞처럼 보인다.")]
        [Range(0.2f, 2f)] public float sight = 1f;
        [Tooltip("모든 소리가 몬스터에게 들리는 거리.")]
        [Range(0.2f, 3f)] public float noise = 1f;
        [Tooltip("떨어지는 빠르기. 작으면 높이 뛰고 멀리 던지며, 물건이 덜 깨진다.")]
        [Range(0.3f, 1.5f)] public float gravity = 1f;
        [Tooltip("골동품의 값.")]
        [Range(0.2f, 3f)] public float value = 1f;
        [Tooltip("골동품에 금이 가기 시작하는 빠르기. 작으면 더 잘 깨진다.")]
        [Range(0.2f, 3f)] public float sturdiness = 1f;

        /// <summary>In one line, for the quest board and the start of the dream.</summary>
        public string Line => DMText.With($"{DMText.Of(displayName)}: {DMText.Of(effect)}");
    }
}
