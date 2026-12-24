using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// One kind of weapon, all its numbers and its look. How it strikes is in the subclass (<see cref="DMMeleeWeaponData"/>,
    /// <see cref="DMRangedWeaponData"/>) and the thing in the dream that goes with it (<see cref="DMMeleeWeapon"/>,
    /// <see cref="DMRangedWeapon"/>). A new weapon of a kind that exists is only a new asset on a copy of the prefab.
    /// </summary>
    public abstract class DMWeaponData : ScriptableObject
    {
        [Tooltip("화면에 나오는 이름.")]
        public string displayName = "무기";
        [Tooltip("쓰는 단추 옆에 나오는 말.")]
        public string useLabel = "쓰기";
        [Tooltip("들고 있는 동안 화면에 무엇을 보일지.")]
        public DMToolHudData hud;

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

        [Header("모양")]
        [Tooltip("임시 모양. 프리팹에 진짜 모델을 넣으면 비운다.")]
        public List<DMWeaponPiece> look = new List<DMWeaponPiece>();
        [Tooltip("손에 들었을 때 눈을 기준으로 한 자리(m)와 기울기.")]
        public Vector3 holdPosition = new Vector3(0.28f, -0.26f, 0.5f);
        public Vector3 holdEuler = new Vector3(-20f, -8f, 0f);

        [Header("바닥에 놓였을 때")]
        [Tooltip("부딪히는 몸의 크기(m)와 가운데.")]
        public Vector3 size = new Vector3(0.2f, 0.2f, 0.8f);
        public Vector3 center = new Vector3(0f, 0f, 0.3f);
        [Tooltip("켜면 길쭉한 둥근 막대라 굴러간다. 끄면 상자.")]
        public bool isRound;
        [Min(0.1f)] public float massKg = 1f;
        [Tooltip("내려놓을 때 앞으로 던져지는 속도(m/s). 걷던 속도에 더해진다.")]
        [Range(0f, 6f)] public float dropSpeed = 1.2f;
        [Tooltip("구르다 멎는 정도. 크면 금방 멎는다.")]
        [Range(0f, 10f)] public float rollDamping = 1.5f;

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
                    by.ServerTellOwner("안전한 방 안에서는 몬스터에게 통하지 않는다");
                }
                return false;
            }
            way.y = 0f;
            if (!target.Health.ServerHit(new DMDefeatHit(damage, staggerSeconds, from, way.normalized * knockback)))
            {
                return false;
            }
            DMSounds.PlayForEveryone(hitSound, point);
            DMNoise.Report(point, hitNoiseRadius, target.gameObject, DMNoiseKind.Weapon);
            return true;
        }
    }
}
