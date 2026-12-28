using UnityEngine;

namespace DreamMovers
{
    /// <summary>A weapon that is swung (<see cref="DMMeleeWeapon"/>): it touches what its blade really passes through.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Weapons/Melee (근접 무기)", fileName = "DMWeapon_NewMelee")]
    public class DMMeleeWeaponData : DMWeaponData
    {
        [Header("휘두르기")]
        [Tooltip("눈에서 무기 끝까지의 거리(m). 집사는 0.7m쯤에서 잡는다.")]
        [Min(0.5f)] public float reach = 1.8f;
        [Tooltip("보는 쪽에서 오른쪽으로 이 각도에서 시작해 왼쪽으로 같은 각도까지 휘두른다.")]
        [Range(5f, 90f)] public float halfAngle = 40f;
        [Tooltip("휘두르기 시작할 때와 끝날 때의 위아래 각도 (아래가 +).")]
        public Vector2 pitch = new Vector2(-18f, 16f);
        [Tooltip("무기의 두께(m). 이만큼 스쳐도 닿은 것이다.")]
        [Range(0.01f, 0.5f)] public float thickness = 0.1f;
        [Tooltip("손잡이에서 무기 끝까지의 길이(m).")]
        [Min(0.1f)] public float gripToTip = 0.8f;
        [Tooltip("눈을 기준으로 한 어깨 자리(m). 휘두르는 동안 무기는 어깨에서 끝을 향해 뻗는다.")]
        public Vector3 shoulder = new Vector3(0.34f, -0.55f, 0f);

        [Header("시간 (초)")]
        [Tooltip("팔을 뒤로 빼는 시간. 이때는 아무것도 맞지 않는다.")]
        [Min(0f)] public float windupSeconds = 0.1f;
        [Tooltip("휘두르는 시간. 이때 닿는 것이 맞는다.")]
        [Min(0.05f)] public float swingSeconds = 0.18f;
        [Tooltip("손을 제자리로 가져오는 시간.")]
        [Min(0f)] public float recoverSeconds = 0.32f;

        [Header("물건 밀기")]
        [Tooltip("닿은 물건을 미는 힘(N·s). 1kg짜리면 이만큼의 속도(m/s)가 붙는다.")]
        [Min(0f)] public float push = 3f;
        [Tooltip("가벼운 물건도 이 속도(m/s)보다 빠르게 날아가지 않는다.")]
        [Min(0f)] public float mostPushSpeed = 3.5f;

        [Header("맞는 느낌")]
        [Tooltip("몬스터에게 맞으면 무기가 이만큼(초) 걸렸다가 나머지를 휘두른다. 모습만 바뀐다. 0이면 걸리지 않는다.")]
        [Range(0f, 0.2f)] public float catchSeconds = 0.07f;
        [Tooltip("휘두르는 끝에 남는 자국의 재질. 비우면 자국이 없다.")]
        public Material trailMaterial;
        [Tooltip("자국이 남아 있는 시간(초)과 굵기(m).")]
        [Range(0f, 0.5f)] public float trailSeconds = 0.1f;
        [Range(0.001f, 0.2f)] public float trailWidth = 0.035f;

        public float TotalSeconds => windupSeconds + swingSeconds + recoverSeconds;

        /// <summary>How far through the swing it is (0..1) this long after the start: slow, then fast.</summary>
        public float Progress(float age)
        {
            float part = Mathf.Clamp01((age - windupSeconds) / swingSeconds);
            return part * part * (3f - 2f * part);
        }

        /// <summary>Where the blade points at that moment of the swing.</summary>
        public Vector3 Direction(Quaternion view, float progress) =>
            view * Quaternion.Euler(Mathf.Lerp(pitch.x, pitch.y, progress), Mathf.Lerp(halfAngle, -halfAngle, progress), 0f) * Vector3.forward;
    }
}
