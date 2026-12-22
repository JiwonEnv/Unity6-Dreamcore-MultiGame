using UnityEngine;

namespace DreamMovers
{
    /// <summary>Part: a doll's footsteps, landing and thread. Crouched dolls are silent, for ears as for monsters.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMDoll), typeof(DMGrab))]
    public class DMDollSounds : MonoBehaviour
    {
        [Tooltip("한 걸음의 길이(m).")]
        [SerializeField, Min(0.1f)] float stride = 1.1f;
        [Tooltip("이 속도(m/s)보다 느리면 발소리가 없다.")]
        [SerializeField, Min(0f)] float quietSpeed = 1.8f;
        [Tooltip("이 속도(m/s)부터 달리는 소리가 난다.")]
        [SerializeField, Min(0f)] float runSpeed = 4f;

        DMDoll doll;
        DMGrab grab;
        DMStride steps;
        bool wasGrounded = true;
        bool wasHolding;

        void Awake()
        {
            doll = GetComponent<DMDoll>();
            grab = GetComponent<DMGrab>();
            steps = new DMStride(stride);
        }

        void Update()
        {
            if (!doll.IsSpawned)
            {
                return;
            }
            Vector3 at = transform.position;
            bool step = steps.Step(at, Time.deltaTime);
            bool grounded = doll.IsGrounded;
            if (step && grounded && !doll.IsCrouched && !doll.IsHiding && steps.Speed >= quietSpeed)
            {
                DMSounds.Play(steps.Speed >= runSpeed ? DMSoundCue.StepRun : DMSoundCue.StepWalk, at, doll.Equipment != null ? doll.Equipment.FootstepScale : 1f);
            }
            if (grounded && !wasGrounded && !doll.IsHiding)
            {
                DMSounds.Play(DMSoundCue.Land, at);
            }
            wasGrounded = grounded;
            bool holding = grab.HeldValuable != null;
            if (holding && !wasHolding)
            {
                DMSounds.Play(DMSoundCue.Grab, at);
            }
            wasHolding = holding;
        }
    }
}
