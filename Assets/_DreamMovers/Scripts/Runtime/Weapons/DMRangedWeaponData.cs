using UnityEngine;

namespace DreamMovers
{
    /// <summary>A weapon that is drawn and let go (<see cref="DMRangedWeapon"/>): its shot is a real thing that flies, drops and bounces.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Weapons/Ranged (쏘는 무기)", fileName = "DMWeapon_NewRanged")]
    public class DMRangedWeaponData : DMWeaponData
    {
        [Header("당기기")]
        [Tooltip("끝까지 당기는 데 걸리는 시간(초).")]
        [Min(0.05f)] public float drawSeconds = 0.7f;
        [Tooltip("이보다 덜 당기고 놓으면 쏘지 않는다 (0~1).")]
        [Range(0f, 0.9f)] public float leastDraw = 0.15f;
        [Tooltip("조금 당겼을 때와 끝까지 당겼을 때 날아가는 속도(m/s).")]
        public Vector2 shotSpeed = new Vector2(9f, 32f);
        [Tooltip("당기는 동안 눈을 기준으로 한 자리(m).")]
        public Vector3 aimPosition = new Vector3(0.1f, -0.25f, 0.62f);
        [Tooltip("점선으로 날아갈 길을 보여 준다.")]
        public bool showPath = true;
        [Tooltip("점선의 재질 (빛을 받지 않는 것이라 어두운 방에서도 보인다).")]
        public Material pathMaterial;

        [Header("날아가는 것")]
        [Tooltip("무게(kg). 무거울수록 맞은 물건이 많이 밀린다.")]
        [Min(0.001f)] public float shotMassKg = 0.03f;
        [Tooltip("지름과 두께(m).")]
        public Vector2 shotSize = new Vector2(0.06f, 0.018f);
        public Color shotColor = new Color(0.85f, 0.25f, 0.3f);
        [Tooltip("벽과 바닥에서 튕기는 정도. 0이면 튕기지 않고 1이면 그대로 튕긴다.")]
        [Range(0f, 1f)] public float bounce = 0.45f;
        [Tooltip("떨어지는 정도. 1이 보통 중력.")]
        [Range(0f, 2f)] public float drop = 1f;
        [Tooltip("몬스터의 몸에서 이만큼(m) 스쳐도 맞은 것으로 친다.")]
        [Min(0f)] public float aimHelp = 0.1f;
        [Tooltip("이보다 느리게 닿으면(m/s) 몬스터가 아파하지 않는다. 바닥을 구르는 것에는 맞지 않는다.")]
        [Min(0f)] public float hurtSpeed = 6f;
        [Tooltip("처음 부딪힌 뒤 사라지기까지의 시간(초). 다시 주워 쓸 수는 없다.")]
        [Min(0.1f)] public float vanishSeconds = 4f;

        [Header("고무줄 모양 (무기 기준, m)")]
        [Tooltip("고무줄이 묶인 두 끝.")]
        public Vector3 bandEnd = new Vector3(0.08f, 0.14f, 0f);
        [Tooltip("놓았을 때 고무줄 가운데의 자리.")]
        public Vector3 pouch = new Vector3(0f, 0.125f, -0.08f);
        [Tooltip("끝까지 당기면 뒤로 가는 거리.")]
        [Range(0f, 0.5f)] public float drawBack = 0.2f;
        public Color bandColor = new Color(0.86f, 0.72f, 0.45f);
        [Tooltip("놓으면 고무줄이 앞으로 이만큼 지나쳤다가 떨며 멈춘다 (당긴 만큼에 견준 비율).")]
        [Range(0f, 1f)] public float bandOvershoot = 0.55f;
        [Tooltip("떨림이 멈추기까지의 시간(초).")]
        [Range(0.05f, 1f)] public float bandSettleSeconds = 0.3f;

        [Header("당기는 소리")]
        [Tooltip("당기는 동안 이만큼 나누어 소리가 나고, 갈수록 커진다.")]
        [Range(0, 6)] public int drawSounds = 3;
        public DMSoundCue drawSound = DMSoundCue.SlingDraw;
        public DMSoundCue readySound = DMSoundCue.SlingReady;

        /// <summary>Where the let-go band is (as <see cref="DMSlingBand.Pose"/>, below 0 in front), so long after a shot.</summary>
        public float BandAfter(float seconds)
        {
            const float Swings = 3f;
            float gone = seconds / bandSettleSeconds;
            return gone < 0f || gone >= 1f ? 0f : -bandOvershoot * (1f - gone) * (1f - gone) * Mathf.Cos(gone * Swings * Mathf.PI * 2f);
        }

        public float SpeedAt(float power) => Mathf.Lerp(shotSpeed.x, shotSpeed.y, power);

        /// <summary>
        /// Where a shot starts and how fast it goes: from between the fork's ends, toward what the eye looks at, so it lands
        /// near the crosshair and drops from there.
        /// </summary>
        public void Launch(DMDoll by, Transform weapon, Vector3 aim, float power, out Vector3 from, out Vector3 velocity)
        {
            Vector3 eye = by.EyePosition;
            from = eye + Quaternion.LookRotation(aim) * (aimPosition + new Vector3(0f, bandEnd.y, 0f));
            Vector3 way = aim;
            if (DMPhysics.Linecast(eye, from, by.transform, weapon, out _))
            {
                // Right against something: straight from the eye.
                from = eye + aim * 0.15f;
            }
            else
            {
                const float Far = 20f;
                float distance = DMPhysics.Linecast(eye, eye + aim * Far, by.transform, weapon, out RaycastHit hit) ? hit.distance : Far;
                if (distance > 1.5f)
                {
                    way = (eye + aim * distance - from).normalized;
                }
            }
            velocity = way * SpeedAt(power);
        }
    }
}
