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
        [Header("감각과 기억")]
        [Tooltip("눈. 비우면 못 본다.")]
        public DMSightSettings sight;
        [Tooltip("귀. 비우면 못 듣는다.")]
        public DMHearingSettings hearing;
        [Tooltip("얼마나 빨리 알아채고 얼마나 오래 기억하는지.")]
        public DMAwarenessSettings awareness;
        [Tooltip("놓친 인형을 찾는 방법.")]
        public DMSearchSettings search;

        [Header("모습")]
        [Tooltip("다리, 들썩임, 숨, 한 걸음의 길이.")]
        public DMGaitSettings gait;
    }
}
