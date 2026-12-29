using UnityEngine;

namespace DreamMovers
{
    /// <summary>How a doll moves and how far its steps are heard (<see cref="DMDoll"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Doll/Doll Settings (인형 움직임)", fileName = "DMDoll_New")]
    public class DMDollSettings : ScriptableObject
    {
        [Header("빠르기 (m/s)")]
        [Tooltip("집사의 추격(DMMonster_CandleButler)보다 빨라야 걸어서 도망칠 수 있다.")]
        [Min(0f)] public float walkSpeed = 3.3f;
        [Min(0f)] public float sprintSpeed = 5.2f;
        [Tooltip("웅크린 걸음은 소리가 나지 않는다.")]
        [Min(0f)] public float crouchSpeed = 1.5f;
        [Tooltip("무거운 것을 들거나 놓을 때 걸음이 바뀌는 빠르기 (1초에 걸음의 몇 배). 클수록 바로 느려진다.")]
        [Min(0.1f)] public float loadPerSecond = 1.5f;
        [Min(0f)] public float jumpSpeed = 3.8f;
        [Tooltip("땅에 닿기 이만큼 전(초)에 눌러도 닿자마자 점프한다.")]
        [Range(0f, 0.3f)] public float jumpEarlySeconds = 0.12f;
        [Tooltip("발판 끝을 벗어난 뒤 이만큼(초)까지는 점프할 수 있다.")]
        [Range(0f, 0.3f)] public float jumpLateSeconds = 0.1f;
        [Tooltip("공중에서 방향을 바꿀 수 있는 정도.")]
        [Range(0f, 1f)] public float airControl = 0.35f;

        [Header("시선")]
        [Tooltip("마우스 1픽셀에 도는 각도. 설정 화면의 감도가 여기에 곱해진다.")]
        [Min(0f)] public float lookSensitivity = 0.1f;

        [Header("친구에게 보이는 몸짓 (모습만, 몬스터의 눈과 귀에는 영향 없음)")]
        [Tooltip("위를 볼 때 고개가 젖혀지는 가장 큰 각도.")]
        [Range(0f, 85f)] public float headUp = 40f;
        [Tooltip("아래를 볼 때 고개가 숙여지는 가장 큰 각도.")]
        [Range(0f, 85f)] public float headDown = 35f;
        [Tooltip("가장 크게 말할 때 고개가 뒤로 젖혀지는 각도. 목소리 크기를 따라 움직인다.")]
        [Range(0f, 60f)] public float talkTip = 28f;
        [Tooltip("걸을 때 좌우로 뒤뚱거리는 각도.")]
        [Range(0f, 30f)] public float rock = 7f;
        [Tooltip("걸음마다 몸이 들썩이는 높이(m).")]
        [Range(0f, 0.2f)] public float hop = 0.04f;
        [Tooltip("뒤뚱거리는 한 걸음의 길이(m). 발소리 간격과는 따로다.")]
        [Min(0.1f)] public float rockStride = 0.55f;
        [Tooltip("나타나거나 되살아날 때 몸이 바닥에서 뿅 하고 부풀어 오르는 시간(초). 0이면 바로 나타난다.")]
        [Range(0f, 1.5f)] public float popSeconds = 0.45f;
        [Tooltip("부풀 때 제 크기를 넘었다가 돌아오는 정도. 0이면 넘지 않는다.")]
        [Range(0f, 4f)] public float popSpring = 1.7f;

        [Header("몬스터가 듣는 거리 (m)")]
        [Min(0f)] public float sprintNoiseRadius = 8f;
        [Tooltip("작은 소리. 종 달린 말이 고개를 돌리고, 계속 들리면 달려온다.")]
        [Min(0f)] public float walkNoiseRadius = 4f;
        [Min(0f)] public float landingNoiseRadius = 5f;

        [Header("발소리 간격 (초)")]
        [Min(0.05f)] public float sprintStepSeconds = 0.35f;
        [Min(0.05f)] public float walkStepSeconds = 0.5f;
    }
}
