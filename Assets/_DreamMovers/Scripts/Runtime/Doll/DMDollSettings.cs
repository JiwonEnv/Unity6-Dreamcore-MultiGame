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
