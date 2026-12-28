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
        [Tooltip("의심 가는 곳으로 확인하러 갈 때의 속도.")]
        [Min(0f)] public float investigateSpeed = 1.1f;
        [Tooltip("경계하며 둘러보러 다닐 때와, 놓친 뒤 다음 자리로 갈 때의 속도.")]
        [Min(0f)] public float warySpeed = 1.9f;

        [Header("의심")]
        [Tooltip("물건이 옮겨져 있으면 와서 살핀다. 비우면 물건에는 신경 쓰지 않는다.")]
        public DMTraceSettings traces;
        [Tooltip("멈춰 서서 그쪽을 바라보는 시간(초). 그 뒤에 확인하러 간다.")]
        [Min(0f)] public float stareSeconds = 1.2f;
        [Tooltip("확인하러 간 자리에서 둘러보는 시간(초).")]
        [Min(0f)] public float investigateSeconds = 2.6f;
        [Tooltip("확인이 이 시간(초)을 넘으면 그만둔다.")]
        [Min(1f)] public float investigateMaxSeconds = 14f;

        [Header("고개와 몸")]
        [Tooltip("순찰 중 고개를 좌우로 돌리는 각도. 매번 조금씩 다르다. 촛불도 같이 돈다.")]
        [Range(0f, 90f)] public float glanceAngle = 58f;
        [Tooltip("한 방향(앞, 한쪽, 앞, 반대쪽)을 보고 있는 시간(초)의 최소와 최대.")]
        public Vector2 glanceHoldSeconds = new Vector2(0.7f, 1.7f);
        [Tooltip("고개가 가장 빨리 돌 때의 속도(도/초).")]
        [Min(1f)] public float headTurnSpeed = 170f;
        [Tooltip("고개가 움직이기 시작하고 멈출 때 부드러워지는 시간(초). 클수록 굼뜨다.")]
        [Min(0.01f)] public float headTurnSmooth = 0.22f;
        [Tooltip("고개가 몸에서 돌아갈 수 있는 최대 각도.")]
        [Range(0f, 120f)] public float headLimit = 80f;
        [Tooltip("몸이 가장 빨리 돌 때의 속도(도/초). 고개보다 느려서 고개가 먼저 돌아간다.")]
        [Min(1f)] public float bodyTurnSpeed = 130f;
        [Tooltip("몸이 부드럽게 돌기 시작하고 멈추는 시간(초).")]
        [Min(0.01f)] public float bodyTurnSmooth = 0.3f;
        [Tooltip("추격할 때는 고개와 몸이 이 배로 빨리 돈다.")]
        [Min(1f)] public float chaseTurnBoost = 2f;
        [Tooltip("한 자리를 살필 때 좌우로 둘러보는 각도.")]
        [Range(0f, 170f)] public float sweepAngle = 110f;

        [Header("촛불")]
        [Tooltip("촛불 빛이 닿는 거리(m). 빛은 인형을 밝혀서 더 잘 보이게 한다.")]
        [Min(0.1f)] public float candleRange = 10f;
        [Tooltip("촛불 빛이 퍼지는 각도(좌우 각각).")]
        [Range(1f, 80f)] public float candleHalfAngle = 32f;
        [Tooltip("눈치채 갈수록 촛불이 붉어진다. 거의 다 눈치챘을 때 추격 색에 얼마나 가까운지(0~1).")]
        [Range(0f, 1f)] public float candleBlush = 0.45f;
        [Tooltip("눈치채 갈수록 촛불이 떨린다. 밝기가 줄었다 늘었다 하는 폭(0~1). \"화면 움직임 줄이기\"를 켠 사람에게는 떨리지 않는다.")]
        [Range(0f, 0.8f)] public float candleFlicker = 0.3f;
        [Tooltip("촛불이 떨리는 빠르기(초당).")]
        [Range(0.5f, 8f)] public float candleFlickersPerSecond = 5f;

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
