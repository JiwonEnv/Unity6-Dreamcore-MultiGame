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

        [Header("모양")]
        public Color threadColor = new Color(1f, 0.35f, 0.55f);
    }
}
