using UnityEngine;

namespace DreamMovers
{
    /// <summary>How a long tool is held by its handle (<see cref="DMToolGrip"/>): where the handle and the working end are, and how it follows.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Parts/Tool Grip (손잡이로 쥐기)", fileName = "DMToolGrip_New")]
    public class DMToolGripSettings : ScriptableObject
    {
        [Header("도구의 어디 (도구 기준 m, 긴 쪽이 y)")]
        [Tooltip("손잡이. 도구의 어디를 집어도 실은 여기에 걸린다.")]
        public Vector3 handle = new Vector3(0f, 0.35f, 0f);
        [Tooltip("일하는 끝. 보고 있는 바닥을 따라간다. 대걸레는 걸레 머리의 가운데.")]
        public Vector3 tip = new Vector3(0f, -0.65f, 0f);

        [Header("쥐는 자세")]
        [Tooltip("눈에서 손까지 (m, x 오른쪽, y 위, z 앞). 자루가 이쪽으로 기운다. x가 0.32보다 작으면 자루가 몸에 걸린다.")]
        public Vector3 hand = new Vector3(0.42f, -0.42f, 0.25f);

        [Header("일하는 끝이 닿는 곳")]
        [Tooltip("몸에서 이보다 가까이는 오지 않는다(m).")]
        [Min(0f)] public float nearest = 0.5f;
        [Tooltip("몸에서 이보다 멀리는 가지 않는다(m). 더 먼 곳을 보면 그쪽으로 여기까지만 뻗는다.")]
        [Min(0.1f)] public float farthest = 1.4f;
        [Tooltip("닿은 면에서 끝의 가운데까지(m). 걸레 두께의 절반쯤.")]
        [Min(0f)] public float clearance = 0.07f;
        [Tooltip("시선이 아래로 이 각도(도)보다 덜 내려가 있으면 들고 다니는 것으로 보고 바닥에서 뗀다.")]
        [Range(-45f, 60f)] public float liftAbove = 8f;
        [Tooltip("들고 다닐 때 바닥에서 떼는 높이(m).")]
        [Min(0f)] public float liftMetres = 0.2f;
        [Tooltip("끝이 면에서 이만큼(m) 안에 있으면 닿은 것으로 친다. 크면 너그럽다.")]
        [Min(0f)] public float touchMetres = 0.12f;

        [Header("따라오는 힘")]
        [Tooltip("클수록 시선에 딱 붙어 따라온다.")]
        [Range(2f, 40f)] public float frequency = 16f;
        [Tooltip("1이면 흔들림 없이 멈춘다. 낮으면 출렁인다.")]
        [Range(0.2f, 2f)] public float dampingRatio = 1f;
        [Tooltip("당기는 가속도의 한계(m/s²). 가구에 걸리면 이 힘으로만 민다.")]
        [Min(1f)] public float maxPull = 150f;
        [Tooltip("돌리는 가속도의 한계(rad/s²).")]
        [Min(1f)] public float maxTurn = 400f;
        [Tooltip("집은 뒤 이 시간(초) 동안은 멀리 있어도 실이 끊어지지 않는다. 바닥에 누운 것이 손으로 오는 시간이다.")]
        [Min(0f)] public float arriveSeconds = 1f;
    }
}
