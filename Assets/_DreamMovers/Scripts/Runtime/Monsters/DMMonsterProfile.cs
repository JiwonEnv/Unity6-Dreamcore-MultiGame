using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Everything that can be tuned about one monster, in one asset: what every monster has is here, what only this kind does
    /// is in its own class (<see cref="DMButlerProfile"/>, <see cref="DMBellHorseProfile"/>). A variant (a faster butler for
    /// a later dream) is a copy of the asset on a copy of the prefab. Shared files: the game only reads them, whatever
    /// changes while playing lives on the monster.
    /// </summary>
    public abstract class DMMonsterProfile : ScriptableObject
    {
        [Header("잡기")]
        [Tooltip("몸이 닿는 거리에서 이만큼(m) 더 멀리까지 잡는다.")]
        [Min(0f)] public float catchRadius = 0.4f;
        [Tooltip("손을 뻗고 나서 잡기까지의 시간(초). 이 사이에 벗어나면 안 잡힌다.")]
        [Min(0f)] public float catchWindup = 0.3f;

        [Header("감각과 기억")]
        [Tooltip("눈. 비우면 못 본다.")]
        public DMSightSettings sight;
        [Tooltip("귀. 비우면 못 듣는다.")]
        public DMHearingSettings hearing;
        [Tooltip("얼마나 빨리 알아채고 얼마나 오래 기억하는지.")]
        public DMAwarenessSettings awareness;
        [Tooltip("놓친 인형을 찾는 방법.")]
        public DMSearchSettings search;
    }
}
