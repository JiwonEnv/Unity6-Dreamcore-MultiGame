using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// One kind of weapon: its numbers. How it strikes is in the subclass (<see cref="DMMeleeWeaponData"/>,
    /// <see cref="DMRangedWeaponData"/>) and the thing in the dream that goes with it (<see cref="DMMeleeWeapon"/>,
    /// <see cref="DMRangedWeapon"/>). A new weapon of a kind that exists is only a new asset on a copy of the prefab.
    /// </summary>
    public abstract class DMWeaponData : DMHandToolData
    {
        [Header("때리기")]
        [Tooltip("세기. 맞은 몬스터의 체력이 이만큼 준다.")]
        [Min(1)] public int damage = 1;
        [Tooltip("맞은 몬스터가 비틀거리는 시간(초).")]
        [Min(0f)] public float staggerSeconds = 1f;
        [Tooltip("맞은 몬스터가 밀려나는 거리(m).")]
        [Range(0f, 3f)] public float knockback = 0.3f;
        [Tooltip("한 번 쓰고 다시 쓰기까지의 시간(초).")]
        [Min(0.05f)] public float cooldown = 0.9f;

        [Header("소리")]
        [Tooltip("쓸 때 나는 소리가 몬스터에게 들리는 거리(m).")]
        [Min(0f)] public float noiseRadius = 4f;
        [Tooltip("맞았을 때 나는 소리가 몬스터에게 들리는 거리(m).")]
        [Min(0f)] public float hitNoiseRadius = 9f;
        public DMSoundCue useSound = DMSoundCue.WeaponSwing;
        public DMSoundCue hitSound = DMSoundCue.WeaponHit;

        /// <summary>
        /// Server: this weapon met that monster. True when it hurt. From is where whoever used it stood: out of a safe room
        /// nothing is hurt, because monsters cannot come in there either.
        /// </summary>
        public bool ServerStrike(DMMonster target, Vector3 point, Vector3 way, Vector3 from, DMDoll by)
        {
            if (DMSafeZone.Contains(from))
            {
                if (by != null && by.IsSpawned)
                {
                    by.ServerTellOwner(DMText.Key("안전한 방 안에서는 몬스터에게 통하지 않는다"));
                }
                return false;
            }
            way.y = 0f;
            if (!target.Health.ServerHit(new DMDefeatHit(damage, staggerSeconds, from, way.normalized * knockback)))
            {
                return false;
            }
            if (by != null)
            {
                DMDeeds.Add(by.OwnerClientId, DMDeed.Hit);
            }
            DMSounds.PlayForEveryone(hitSound, point);
            DMNoise.Report(point, hitNoiseRadius, target.gameObject, DMNoiseKind.Weapon);
            return true;
        }
    }
}
