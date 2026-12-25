using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// What every monster ability has: how long it warns, lasts and leaves the monster open, how often it comes, and what is
    /// heard. What one ability adds is in its own class. Shared files: the game only reads them.
    /// </summary>
    public abstract class DMAbilitySettings : ScriptableObject
    {
        [Header("시간 (초)")]
        [Tooltip("예고. 이 사이에 피하거나 막을 수 있다.")]
        [Min(0f)] public float windupSeconds = 0.5f;
        [Tooltip("실행이 적어도 이만큼은 이어진다. 너무 짧으면 친구의 화면에서 안 보인다.")]
        [Min(0.1f)] public float activeSeconds = 0.1f;
        [Tooltip("끝나고 빈틈을 보이는 시간.")]
        [Min(0f)] public float recoverySeconds = 0.5f;
        [Tooltip("실행한 뒤 다시 예고하기까지 걸리는 시간. 빈틈보다 짧으면 빈틈이 끝나자마자 다시 쓴다.")]
        [Min(0f)] public float cooldownSeconds;

        [Header("서 있기")]
        [Tooltip("예고하는 동안 멈춰 선다.")]
        public bool standsInWindup = true;
        [Tooltip("빈틈 동안 멈춰 선다.")]
        public bool standsInRecovery = true;

        [Header("소리")]
        public DMSoundCue windupCue;
        public DMSoundCue activeCue;
        public DMSoundCue recoveryCue;

        [Header("몸짓 (진짜 모델이 오기 전까지)")]
        public DMAbilityPose windupPose;
        public DMAbilityPose activePose;
        public DMAbilityPose recoveryPose;
    }
}
