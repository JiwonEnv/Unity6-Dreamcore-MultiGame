using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// How much danger this player is in, 0..1, from what everyone sees anyway: a monster after someone, and how near it is.
    /// It rises quickly and falls slowly, so slipping away feels like getting away. For ears only (<see cref="DMMusic"/>);
    /// no monster knows of it.
    /// </summary>
    public class DMTension
    {
        /// <summary>When the chase music comes in and how the other music makes room for it.</summary>
        [Serializable]
        public class Settings
        {
            [Tooltip("쫓는 몬스터가 이보다 가까우면(m) 가장 크게 들린다.")]
            [Min(0f)] public float near = 6f;
            [Tooltip("이보다 멀면(m) 안 들린다.")]
            [Min(0.1f)] public float far = 18f;
            [Tooltip("의심하거나 찾아다닐 때의 크기. 쫓을 때가 1.")]
            [Range(0f, 1f)] public float whileSearching = 0.35f;
            [Tooltip("다 커지는 데 걸리는 시간(초).")]
            [Min(0.01f)] public float riseSeconds = 0.8f;
            [Tooltip("다 잦아드는 데 걸리는 시간(초).")]
            [Min(0.01f)] public float fallSeconds = 5f;
            [Tooltip("가장 크게 들릴 때 원래 음악을 얼마나 줄일지. 1이면 안 들린다.")]
            [Range(0f, 1f)] public float duck = 0.6f;
        }

        public float Level { get; private set; }

        public void Update(Settings settings, float deltaTime)
        {
            // Caught already, or no dream at all: nothing left to fear, and no slow dying away into the next place.
            DMDoll doll = DMDoll.Local;
            bool over = doll == null || !DMMonster.RoundIsOn || DMMonster.All.Count == 0;
            float wanted = over ? 0f : Wanted(settings, doll.transform.position);
            Level = Mathf.MoveTowards(Level, wanted, deltaTime / (over || wanted > Level ? settings.riseSeconds : settings.fallSeconds));
        }

        static float Wanted(Settings settings, Vector3 ears)
        {
            float most = 0f;
            foreach (DMMonster monster in DMMonster.All)
            {
                float away = Vector3.Distance(monster.transform.position, ears);
                most = Mathf.Max(most, Danger(monster.State, settings) * Mathf.InverseLerp(settings.far, settings.near, away));
            }
            return most;
        }

        public static float Danger(DMMonsterState state, Settings settings) => state switch
        {
            DMMonsterState.Chase => 1f,
            DMMonsterState.Charge => 1f,
            DMMonsterState.Wary => settings.whileSearching,
            DMMonsterState.Search => settings.whileSearching,
            _ => 0f
        };
    }
}
