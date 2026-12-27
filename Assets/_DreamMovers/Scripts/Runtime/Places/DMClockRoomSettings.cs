using UnityEngine;

namespace DreamMovers
{
    /// <summary>A room full of clocks that strike all at once now and then: noise made there meanwhile hardly carries (GDD 6.3).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Clock Room (시계 방)", fileName = "DMClockRoom_New")]
    public class DMClockRoomSettings : ScriptableObject
    {
        [Tooltip("시계가 걸릴 방. 맵 생성기에 적힌 이름(방 이름 목록과 같은 이름).")]
        public string room = "ClockStudy";

        [Header("울리는 때")]
        [Tooltip("이만큼(초)마다 한 번씩 모든 시계가 울린다.")]
        [Min(5f)] public float every = 40f;
        [Tooltip("울리는 시간(초).")]
        [Min(1f)] public float seconds = 10f;
        [Tooltip("울리는 동안 그 방에서 난 소리가 퍼지는 거리의 배수. 0이면 아무것도 들리지 않고, 1이면 그대로다. 집사의 손종은 묻히지 않는다.")]
        [Range(0f, 1f)] public float noise = 0.25f;

        [Header("소리")]
        [Tooltip("종소리 한 번. 비우면 조용히 울린다.")]
        public DMSound strike;
        [Tooltip("종소리 사이의 시간(초).")]
        [Min(0.2f)] public float strikeEvery = 1.25f;

        [Header("시계")]
        [Tooltip("벽 하나에 거는 시계의 수. 문이 있는 자리에는 걸지 않는다.")]
        [Range(0, 4)] public int clocksPerWall = 3;
        [Tooltip("시계의 높이(m).")]
        [Min(0.5f)] public float clockHeight = 2.4f;
        [Tooltip("시계의 지름(m).")]
        [Min(0.1f)] public float clockSize = 0.6f;
    }
}
