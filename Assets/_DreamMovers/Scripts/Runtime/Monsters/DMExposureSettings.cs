using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// How what a doll is doing, and the light it stands in, changes how easily it is noticed (<see cref="DMDollExposure"/>).
    /// Every part can be turned off on its own.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Doll Exposure (들키기 쉬움)", fileName = "DMExposure_New")]
    public class DMExposureSettings : ScriptableObject
    {
        [Header("움직임 (1 = 그대로, 2 = 두 배 빨리 들킴)")]
        public bool useMotion = true;
        [Tooltip("가로: 빠르기(m/s). 가만히 0, 웅크려 이동 1.5, 걷기 3.3, 달리기 5.2.")]
        public AnimationCurve speedSpot = DMSightSettings.Line(0f, 0.45f, 0.3f, 0.5f, 1.5f, 0.75f, 3.3f, 1f, 5.2f, 1.7f);
        [Tooltip("움직임이 이만큼 넘게 눈에 띄면, 잡혔을 때 '뛰다가 들켰다'고 알려 준다. 들키는 빠르기와는 관계없다.")]
        [Min(0f)] public float ranFrom = 1.2f;

        [Header("자세와 짐")]
        public bool usePosture = true;
        [Tooltip("웅크렸을 때. 움직임에 더해 곱한다.")]
        [Min(0f)] public float crouchedSpot = 0.65f;
        [Tooltip("큰 물건을 들었을 때.")]
        [Min(0f)] public float heavySpot = 1.25f;

        [Header("빛")]
        public bool useLight = true;
        [Tooltip("가로: 인형이 선 자리의 밝기(0 = 캄캄함, 1 = 햇빛).")]
        public AnimationCurve lightSpot = DMSightSettings.Line(0f, 0.3f, 0.2f, 0.45f, 0.5f, 0.85f, 0.8f, 1f);
        [Tooltip("이 밝기부터는 잡혔을 때 '밝은 곳에서 눈에 띄었다'고 알려 준다. 들키는 빠르기와는 관계없다.")]
        [Range(0f, 1f)] public float brightFrom = 0.5f;

        [Header("발소리가 들리는 거리")]
        [Tooltip("큰 물건을 들었을 때.")]
        [Min(0f)] public float heavyFootsteps = 1f;

        [Header("기준")]
        [Tooltip("이 무게(kg) 이상이면 큰 물건이다.")]
        [Min(0f)] public float heavyKg = 20f;

        /// <summary>How easily a doll is noticed: 1 is one that walks in good light.</summary>
        /// <param name="crouch">What keeping low makes of it (<see cref="crouchedSpot"/>); 1 when it stands.</param>
        /// <param name="brightness">Where it stands, 0..1.</param>
        public float Spot(float speed, float crouch, bool heavy, float brightness) =>
            (useMotion ? speedSpot.Evaluate(speed) : 1f)
            * (usePosture ? crouch : 1f)
            * (usePosture && heavy ? heavySpot : 1f)
            * (useLight ? lightSpot.Evaluate(brightness) : 1f);
    }
}
