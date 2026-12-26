using UnityEngine;

namespace DreamMovers
{
    /// <summary>Part: a doll's footsteps, landing and thread (taking hold, creaking before it snaps). Crouched dolls are silent, for ears as for monsters.</summary>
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

        [Tooltip("이 무게(혼자 들 수 있는 무게에 견준 비율)부터 무거운 것을 드는 소리가 난다.")]
        [SerializeField, Range(0f, 1f)] float heavyFrom = 0.5f;
        [Tooltip("실이 이만큼 당겨지면(1 = 끊어짐) 삐걱거린다.")]
        [SerializeField, Range(0f, 1f)] float creaksFrom = 0.45f;
        [Tooltip("삐걱거리는 간격(초). 앞은 막 시작할 때, 뒤는 끊어지기 직전.")]
        [SerializeField] Vector2 creakSeconds = new Vector2(0.9f, 0.3f);

        DMDoll doll;
        DMGrab grab;
        DMStride steps;
        bool wasGrounded = true;
        bool wasHolding;
        float nextCreak;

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
                DMSounds.Play(steps.Speed >= runSpeed * grab.WalkScale ? DMSoundCue.StepRun : DMSoundCue.StepWalk, at, doll.Equipment != null ? doll.Equipment.FootstepScale : 1f);
            }
            if (grounded && !wasGrounded && !doll.IsHiding)
            {
                DMSounds.Play(DMSoundCue.Land, at);
            }
            wasGrounded = grounded;
            DMValuable item = grab.HeldValuable;
            bool holding = item != null;
            if (holding && !wasHolding)
            {
                DMSounds.Play(DMSoundCue.Grab, at);
                float weight = item.MassKg / grab.MaxLiftKg;
                if (weight >= heavyFrom)
                {
                    DMSounds.Play(DMSoundCue.LiftHeavy, item.transform.position, Mathf.Clamp(weight, 0.4f, 1f));
                }
            }
            wasHolding = holding;
            float strain = grab.Strain;
            if (holding && strain >= creaksFrom && Time.time >= nextCreak)
            {
                float part = Mathf.InverseLerp(creaksFrom, 1f, strain);
                nextCreak = Time.time + Mathf.Lerp(creakSeconds.x, creakSeconds.y, part);
                DMSounds.Play(DMSoundCue.ThreadStrain, item.transform.position, Mathf.Lerp(0.4f, 1f, part));
            }
        }
    }
}
