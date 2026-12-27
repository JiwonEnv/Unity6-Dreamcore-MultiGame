using UnityEngine;

namespace DreamMovers
{
    /// <summary>The carousel that turns by itself in the middle of the carousel hall (GDD 6.2).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Carousel (회전목마)", fileName = "DMCarousel_New")]
    public class DMCarouselSettings : ScriptableObject
    {
        [Tooltip("이 방의 한가운데에 놓인다. 맵 생성기에 적힌 이름(방 이름 목록과 같은 이름).")]
        public string room = "CarouselHall";

        [Header("도는 것")]
        [Tooltip("목마의 수. 많을수록 사이가 좁다.")]
        [Range(1, 10)] public int horses = 5;
        [Tooltip("가운데에서 목마까지의 거리(m).")]
        [Min(1f)] public float radius = 3.2f;
        [Tooltip("한 바퀴 도는 데 걸리는 시간(초). 짧을수록 지나가기 어렵다.")]
        [Min(4f)] public float secondsPerTurn = 16f;
        [Tooltip("목마 하나의 크기(m). 가로, 높이, 길이. 부딪히는 크기이기도 하다.")]
        public Vector3 size = new Vector3(0.5f, 1.1f, 1.4f);

        [Header("몬스터가 지나갈 때")]
        [Tooltip("몬스터가 이만큼(m) 가까우면 목마가 위로 올라가 길을 비켜 준다. 0이면 비켜 주지 않고 그냥 겹친다.")]
        [Min(0f)] public float liftNear = 2f;
        [Tooltip("올라가는 높이(m).")]
        [Min(0f)] public float liftHeight = 2f;
        [Tooltip("오르내리는 빠르기(m/초).")]
        [Min(0.1f)] public float liftSpeed = 2.5f;

        [Header("소리")]
        [Tooltip("음이 살짝 나간 오르골. 비우면 조용히 돈다.")]
        public DMSound music;
        [Tooltip("오르골 소리 사이의 시간(초).")]
        [Min(0.2f)] public float musicEvery = 2.5f;
    }
}
