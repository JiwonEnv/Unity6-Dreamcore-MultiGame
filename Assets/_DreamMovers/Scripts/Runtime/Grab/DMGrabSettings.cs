using UnityEngine;

namespace DreamMovers
{
    /// <summary>The thread a doll grabs with: reach, strength and feel (<see cref="DMGrab"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Doll/Grab Settings (거미줄 잡기)", fileName = "DMGrab_New")]
    public class DMGrabSettings : ScriptableObject
    {
        [Header("거리 (m)")]
        [Min(0f)] public float grabRange = 4f;
        [Min(0f)] public float minHoldDistance = 0.9f;
        [Min(0f)] public float maxHoldDistance = 4f;
        [Tooltip("휠 한 칸에 당기거나 미는 거리.")]
        [Min(0f)] public float holdDistanceStep = 0.25f;
        [Tooltip("참가자가 잡은 점이 물건 겉면에서 이만큼 벗어나도 받아 준다. 그 사이 물건이 조금 움직였을 수 있다.")]
        [Min(0f)] public float grabPointTolerance = 0.3f;

        [Header("힘")]
        [Tooltip("혼자 들 수 있는 가장 무거운 무게(kg). 넘으면 끌리고, 둘이 잡으면 들린다.")]
        [Min(0f)] public float maxLiftKg = 20f;
        [Tooltip("클수록 빨리 따라오지만 멀티에서 더 떨린다.")]
        [Min(0f)] public float springFrequency = 9f;
        [Min(0f)] public float springDampingRatio = 0.9f;
        [Tooltip("물건이 벽에 걸려 이만큼 뒤처지면 줄이 끊어진다.")]
        [Min(0f)] public float breakDistance = 2.5f;

        [Header("무거운 것을 들고 걷기")]
        [Tooltip("가로: 한 사람이 지는 무게(혼자 들 수 있는 무게에 견준 비율. 둘이 들면 반이 된다). 세로: 걷고 달리는 빠르기의 비율. 늘 1이면 느려지지 않는다.")]
        public AnimationCurve walkByLoad = AnimationCurve.Linear(0.2f, 1f, 1f, 0.75f);

        [Header("모양")]
        [Tooltip("빛을 받지 않는 재질. 어두운 방에서도 색이 보여야 한다.")]
        public Material threadMaterial;
        public Color threadColor = new Color(1f, 0.35f, 0.55f);
        [Tooltip("끊어지기 직전의 색.")]
        public Color strainedColor = new Color(1f, 0.12f, 0.08f);
        [Tooltip("물건 쪽 굵기(m). 손 쪽은 눈에 가까워서 더 가늘게 그린다.")]
        [Min(0.001f)] public float threadWidth = 0.015f;
        [Tooltip("편하게 들 때 실이 처지는 정도. 길이에 곱한다.")]
        [Range(0f, 0.3f)] public float threadSag = 0.07f;
        [Tooltip("끊어지기 직전에 떨리는 폭(m).")]
        [Range(0f, 0.05f)] public float threadTremble = 0.012f;
        [Tooltip("잡는 순간 실이 손에서 물건까지 뻗는 시간(초). 잡히는 것 자체는 기다리지 않는다. 0이면 바로 보인다.")]
        [Range(0f, 0.3f)] public float castSeconds = 0.08f;
        [Tooltip("놓거나 끊어졌을 때 실이 튕겨 돌아가는 시간(초). 0이면 바로 사라진다.")]
        [Range(0f, 0.5f)] public float recoilSeconds = 0.18f;
        [Tooltip("뻗거나 튕겨 돌아갈 때 실이 출렁이는 폭(m).")]
        [Range(0f, 0.2f)] public float recoilWave = 0.06f;

        [Header("부딪혔을 때 (든 물건이 어디에 박으면 실이 출렁인다)")]
        [Tooltip("금이 갈 만큼 세게 박았을 때 실이 출렁이는 폭(m). 덜 세면 그만큼 작다. 0이면 출렁이지 않는다.")]
        [Range(0f, 0.2f)] public float joltWave = 0.07f;
        [Tooltip("금이 가는 세기의 이만큼(0~1)보다 약하면 출렁이지 않는다. 바닥에 살짝 스치는 것까지 알리지 않기 위해서다.")]
        [Range(0f, 1f)] public float joltFrom = 0.35f;
        [Tooltip("출렁임과 번쩍임이 잦아드는 시간(초). 0이면 둘 다 없다.")]
        [Range(0f, 1f)] public float joltSeconds = 0.4f;
        [Tooltip("금이 간 순간 실이 번쩍이는 색.")]
        public Color crackColor = new Color(1f, 0.97f, 0.85f);
    }
}
