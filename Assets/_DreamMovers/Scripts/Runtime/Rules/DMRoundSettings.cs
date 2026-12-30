using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The numbers of one dream run: what the slingshots share and how long the result stays up (<see cref="DMGameMode"/>, <see cref="DMGameState"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Round Settings (한 판)", fileName = "DMRoundSettings_New")]
    public class DMRoundSettings : ScriptableObject
    {
        [Tooltip("한 꿈에서 모두가 함께 쓰는 새총 단추의 개수. 쏘면 줄고 다시 채워지지 않는다. 의뢰 에셋에 따로 적으면 그 꿈은 그것을 쓴다.")]
        [Range(0, 200)] public int shots = 12;

        [Header("혼자 남았을 때")]
        [Tooltip("꿈에 한 사람뿐일 때 잡혀도 스스로 다시 일어나는 횟수. 0이면 잡히는 즉시 끝난다. 친구가 있으면 쓰지 않는다.")]
        [Range(0, 5)] public int soloGetUps = 1;
        [Tooltip("잡힌 뒤 다시 일어나기까지의 시간(초).")]
        [Range(0.5f, 20f)] public float soloGetUpSeconds = 5f;
        [Tooltip("일어난 뒤 몬스터가 알아채지도 잡지도 못하는 시간(초).")]
        [Range(0f, 20f)] public float soloSpareSeconds = 5f;

        [Tooltip("잡힌 친구를 구할 때 화면이 돕는 것. 비우면 표시도 안내도 없다.")]
        public DMRescueSettings rescue;

        [Header("판마다 다르게")]
        [Tooltip("꿈의 날씨 목록과 나올 확률. 비우면 날씨가 없다.")]
        public DMDreamWeatherSet weathers;
        [Tooltip("의뢰에 붙는 특별 부탁의 목록과 나올 확률. 비우면 부탁이 없다.")]
        public DMFavorSet favors;

        [Tooltip("할 일 종류마다 시작 지점 옆에 놓이는 도구. 그 할 일이 있는 꿈에만 놓인다.")]
        public List<DMTaskTools> taskTools = new List<DMTaskTools>();
        [Tooltip("모든 꿈의 아무 방에나 놓이는 도구. 비우면 없다.")]
        public List<DMFoundTool> foundTools = new List<DMFoundTool>();

        [Header("맵")]
        [Tooltip("꿈속 방들의 이름과 방마다 다른 점. 비우면 이름이 보이지 않는다.")]
        public DMRoomNames roomNames;
        [Tooltip("회전목마 홀에서 저절로 도는 회전목마. 비우면 회전목마가 없다.")]
        public DMCarouselSettings carousel;
        [Tooltip("지붕이 덮여 어둡고 촛불이 켜진 방. 비우면 다른 방처럼 밝다.")]
        public DMDarkRoomSettings darkRoom;
        [Tooltip("시계들이 가끔 한꺼번에 울려서 소리를 묻어 주는 방. 비우면 시계가 없다.")]
        public DMClockRoomSettings clockRoom;
        [Tooltip("벽에 남은 짧은 낙서. 비우면 없다.")]
        public DMWallWordsSettings wallWords;
        [Tooltip("지도 기계에 보이는 지도의 모양과 규칙. 비우면 지도가 없다.")]
        public DMMapSettings map;
        [Tooltip("집사가 순찰하다 다락 침실에도 들른다. 끄면 다락은 쫓길 때 말고는 집사가 오지 않는 곳이다.")]
        public bool butlerVisitsAttic = true;
        [Tooltip("골동품이 어울리는 방(골동품 에셋의 Home Room)에 놓일 확률. 0이면 어디에나 고르게 놓인다. 그 방에 자리가 없으면 다른 방에 놓인다.")]
        [Range(0f, 1f)] public float homeRoomChance = 0.6f;

        [Header("판 기록")]
        [Tooltip("몬스터를 숫자로 조절하려고 판마다 있었던 일을 적는 것.")]
        public DMRunLogSettings runLog = new DMRunLogSettings();

        [Header("판의 시작과 끝")]
        [Tooltip("결과 화면을 보여 주고 공방으로 돌아가기까지의 시간(초).")]
        [Min(1f)] public float summarySeconds = 8f;
        [Tooltip("생성된 맵에서 몬스터가 다닐 길이 이 시간(초) 안에 준비되지 않으면 판을 시작하지 않고 돌아간다.")]
        [Min(1f)] public float navReadyTimeoutSeconds = 30f;
    }
}
