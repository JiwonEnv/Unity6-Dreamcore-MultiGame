using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Lets a small charm swing from its pivot (an ornament or bell hanging on the doll's clothes). Looks only: no
    /// rigidbody or collider, and nothing to sync. The pivot is this transform; the charm hangs along its -Y.
    /// The parent's +Z must point away from the clothes, so the charm never swings into the body.
    /// </summary>
    public class DMDangle : MonoBehaviour
    {
        const float MaxStep = 1f / 120f;
        /// <summary>A pivot that moves further than this in one frame was teleported, not swung.</summary>
        const float TeleportDistance = 0.5f;

        [Tooltip("Pivot to the centre of the hanging weight (m).")]
        [SerializeField, Min(0.001f)] float length = 0.07f;
        [Tooltip("Keeps the weight's centre this far off the clothes (m); about its radius.")]
        [SerializeField, Min(0f)] float clearance = 0.026f;
        [Tooltip("How quickly the swing dies down (1/s).")]
        [SerializeField, Min(0f)] float damping = 3f;

        Vector3 weight;
        Vector3 velocity;
        Vector3 lastPivot;
        Vector3 lastOutward;

        public void Setup(float length, float clearance)
        {
            this.length = length;
            this.clearance = clearance;
        }

        void OnEnable() => ResetSwing();

        // after the Animator has posed the bones
        void LateUpdate() => Step(Time.deltaTime);

        /// <summary>Hangs still, straight down.</summary>
        public void ResetSwing()
        {
            lastPivot = transform.position;
            lastOutward = transform.parent.forward;
            velocity = Vector3.zero;
            weight = Constrain(lastPivot + Vector3.down * length, lastPivot, lastOutward);
            Pose();
        }

        public void Step(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            Vector3 pivot = transform.position;
            Vector3 outward = transform.parent.forward;
            if ((pivot - lastPivot).sqrMagnitude > TeleportDistance * TeleportDistance)
            {
                ResetSwing();
                return;
            }
            // a hitch must not turn into hundreds of steps
            deltaTime = Mathf.Min(deltaTime, 0.1f);
            int steps = Mathf.CeilToInt(deltaTime / MaxStep);
            float dt = deltaTime / steps;
            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps;
                velocity = (velocity + Physics.gravity * dt) * Mathf.Exp(-damping * dt);
                Vector3 moved = Constrain(weight + velocity * dt, Vector3.Lerp(lastPivot, pivot, t),
                    Vector3.Slerp(lastOutward, outward, t));
                velocity = (moved - weight) / dt;
                weight = moved;
            }
            lastPivot = pivot;
            lastOutward = outward;
            Pose();
        }

        /// <summary>On the end of the string, and on the outer side of the clothes.</summary>
        Vector3 Constrain(Vector3 point, Vector3 pivot, Vector3 outward)
        {
            Vector3 arm = (point - pivot).normalized;
            float least = Mathf.Clamp01(clearance / length);
            if (Vector3.Dot(arm, outward) < least)
            {
                Vector3 along = Vector3.ProjectOnPlane(arm, outward).normalized;
                arm = along * Mathf.Sqrt(1f - least * least) + outward * least;
            }
            return pivot + arm * length;
        }

        void Pose()
        {
            Vector3 up = (lastPivot - weight).normalized;
            transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(lastOutward, up), up);
        }
    }
}
