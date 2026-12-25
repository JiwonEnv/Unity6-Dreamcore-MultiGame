using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: a monster's footsteps, the sound of each thing it starts to do, and getting hurt. Everything comes from what is
    /// synced already, so it sends nothing. What its abilities sound like is in their own settings.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMMonster))]
    public class DMMonsterSounds : MonoBehaviour
    {
        [Serializable]
        public struct StateSound
        {
            [Tooltip("이 상태가 될 때")]
            public DMMonsterState state;
            public DMSoundCue cue;
        }

        [SerializeField] DMSoundCue step = DMSoundCue.ButlerStep;
        [Tooltip("한 걸음의 길이(m).")]
        [SerializeField, Min(0.1f)] float stride = 0.8f;
        [SerializeField] List<StateSound> states = new List<StateSound>();
        [Tooltip("맞았을 때.")]
        [SerializeField] DMSoundCue hurt = DMSoundCue.MonsterHurt;
        [Tooltip("쓰러져 사라질 때.")]
        [SerializeField] DMSoundCue defeated = DMSoundCue.MonsterDefeated;

        DMMonster monster;
        DMStride steps;
        DMMonsterState lastState;
        /// <summary>Health when last looked; below 0 before the first look.</summary>
        int lastHealth = -1;

        void Awake()
        {
            monster = GetComponent<DMMonster>();
            steps = new DMStride(stride);
        }

        void Update()
        {
            if (!monster.IsSpawned)
            {
                return;
            }
            Vector3 at = transform.position;
            if (steps.Step(at, Time.deltaTime) && steps.Speed > 0.3f)
            {
                DMSounds.Play(step, at);
            }
            DMMonsterState state = monster.State;
            if (state != lastState)
            {
                lastState = state;
                foreach (StateSound sound in states)
                {
                    if (sound.state == state)
                    {
                        DMSounds.Play(sound.cue, at + Vector3.up);
                    }
                }
            }
            if (monster.Health != null && monster.Health.Left != lastHealth)
            {
                if (monster.Health.Left < lastHealth)
                {
                    DMSounds.Play(monster.Health.IsDefeated ? defeated : hurt, at + Vector3.up);
                }
                lastHealth = monster.Health.Left;
            }
        }
    }
}
