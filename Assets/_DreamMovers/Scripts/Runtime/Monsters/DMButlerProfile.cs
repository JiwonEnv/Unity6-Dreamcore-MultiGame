using UnityEngine;

namespace DreamMovers
{
    /// <summary>What only the candlestick butler does (<see cref="DMButler"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Butler Profile (촛대 집사)", fileName = "DMMonster_NewButler")]
    public class DMButlerProfile : DMMonsterProfile
    {
        [Header("걷기")]
        [Min(0f)] public float patrolSpeed = 1.4f;
        [Tooltip("걷는 인형(3.3)보다 느리다. 들켜도 이길 수 있는 추격이 되게.")]
        [Min(0f)] public float chaseSpeed = 2.7f;
        [Tooltip("순찰 지점마다 멈춰 서는 시간(초).")]
        [Min(0f)] public float pausePerPoint = 1.5f;
        [Tooltip("수색 자리에서 촛불로 둘러보며 도는 속도(도/초).")]
        [Min(0f)] public float searchTurnSpeed = 90f;

        [Header("순찰 중 두리번거리기")]
        [Tooltip("고개를 좌우로 돌리는 각도. 촛불도 같이 돈다.")]
        [Range(0f, 90f)] public float glanceAngle = 55f;
        [Tooltip("한 방향(앞, 왼쪽, 앞, 오른쪽)을 보고 있는 시간(초).")]
        [Min(0.1f)] public float glanceHoldSeconds = 1.5f;
        [Tooltip("고개 도는 속도(도/초).")]
        [Min(1f)] public float glanceTurnSpeed = 150f;

        [Header("손종")]
        [Tooltip("종소리가 들리는 거리(m).")]
        [Min(0f)] public float bellRadius = 40f;
        [Tooltip("추격 중 종을 다시 울리는 간격(초).")]
        [Min(0.1f)] public float bellInterval = 5f;

        [Header("서랍장")]
        [Tooltip("인형이 숨는 걸 본 서랍장 앞에서 열기 전까지 서 있는 시간(초).")]
        [Min(0f)] public float inspectSeconds = 2f;

        [Header("긴장 조절")]
        [Tooltip("추격이 끝날 때 압박(0~1)이 이보다 크면 한동안 물러난다.")]
        [Range(0f, 1f)] public float breatherAbove = 0.7f;
        [Tooltip("물러나 있는 시간(초). 인형에게서 먼 곳을 돌고 절반 속도로 알아챈다.")]
        [Min(0f)] public float breatherSeconds = 25f;
        [Tooltip("이 시간(초) 동안 조용하면 인형 쪽으로 한 번 간다.")]
        [Min(0f)] public float quietSeconds = 60f;
    }
}
