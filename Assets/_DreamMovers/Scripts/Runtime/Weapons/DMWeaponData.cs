using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// One kind of weapon, all its numbers and its look. How it finds what it hits is in the subclass
    /// (<see cref="DMMeleeWeaponData"/>, <see cref="DMRangedWeaponData"/>); the thing in the dream is a <see cref="DMWeapon"/>.
    /// A new weapon of a kind that exists is only a new asset on a copy of the prefab.
    /// </summary>
    public abstract class DMWeaponData : ScriptableObject
    {
        [Tooltip("화면에 나오는 이름.")]
        public string displayName = "무기";
        [Tooltip("쓰는 단추 옆에 나오는 말.")]
        public string useLabel = "쓰기";

        [Header("때리기")]
        [Tooltip("세기. 맞은 몬스터의 체력이 이만큼 준다.")]
        [Min(1)] public int damage = 1;
        [Tooltip("맞은 몬스터가 비틀거리는 시간(초).")]
        [Min(0f)] public float staggerSeconds = 1f;
        [Tooltip("한 번 쓰고 다시 쓰기까지의 시간(초).")]
        [Min(0.05f)] public float cooldown = 0.9f;

        [Header("횟수")]
        [Tooltip("한 꿈에서 쓸 수 있는 횟수. 0이면 끝없이.")]
        [Range(0, 100)] public int uses;
        [Tooltip("횟수를 세는 말 (예: 단추).")]
        public string usesName = "";
        [Tooltip("다 썼을 때 나오는 말.")]
        public string emptyText = "";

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
        [Tooltip("바닥에 놓였을 때의 상자 크기(m)와 가운데.")]
        public Vector3 size = new Vector3(0.2f, 0.2f, 0.8f);
        public Vector3 center = new Vector3(0f, 0f, 0.3f);
        [Min(0.1f)] public float massKg = 1f;
        [Tooltip("손에 들었을 때 눈을 기준으로 한 자리(m)와 기울기.")]
        public Vector3 holdPosition = new Vector3(0.28f, -0.26f, 0.5f);
        public Vector3 holdEuler = new Vector3(-20f, -8f, 0f);
        [Tooltip("쓸 때 움직이는 모양: 가장 크게 움직인 순간의 자리와 기울기, 걸리는 시간(초).")]
        public Vector3 strikePosition = new Vector3(-0.1f, 0f, 0.35f);
        public Vector3 strikeEuler = new Vector3(60f, -25f, 0f);
        [Min(0.05f)] public float strikeSeconds = 0.35f;

        /// <summary>
        /// Server: what a doll looking this way hits with it, or null. End is where the blow stops: on the monster, on a
        /// wall, or at full reach.
        /// </summary>
        public abstract DMMonster FindTarget(DMDoll by, Transform weapon, Vector3 aim, out Vector3 end);

        /// <summary>Every machine: anything to see between the hand and the end of the blow.</summary>
        public virtual void ShowStrike(Vector3 from, Vector3 end) { }
    }
}
