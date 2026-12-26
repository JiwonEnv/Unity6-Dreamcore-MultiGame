using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Server: how hard one doll's thread pulls on what hangs on it. A capped spring, so light and heavy things follow
    /// equally well until the cap makes the heavy ones a job for two. The numbers are in <see cref="DMGrabSettings"/>.
    /// </summary>
    public class DMThreadPull
    {
        static readonly RaycastHit[] Under = new RaycastHit[8];

        readonly DMGrabSettings settings;
        readonly string owner;
        readonly bool trace;
        float lastTrace;

        public DMThreadPull(DMGrabSettings settings, string owner)
        {
            this.settings = settings;
            this.owner = owner;
            trace = DMArgs.Has("dmgrabtrace");
        }

        /// <summary>One physics step.</summary>
        /// <param name="offset">From the grab point to where it should hang.</param>
        /// <param name="facing">Which way the holder looks, for something held at a chosen angle.</param>
        public void Apply(DMValuable item, Vector3 grabPoint, Vector3 offset, DMHeldTurn turn, Quaternion facing)
        {
            Rigidbody body = item.Body;
            // Gravity compensation is shared between holders; otherwise two holders would fling light items upward.
            float mass = item.MassKg;
            int holders = Mathf.Max(1, item.NumHolders);
            Vector3 accel = offset * (settings.springFrequency * settings.springFrequency)
                - body.GetPointVelocity(grabPoint) * (2f * settings.springDampingRatio * settings.springFrequency)
                - Physics.gravity / holders;

            // The cap is what makes heavy items a two-person job.
            float strength = settings.maxLiftKg * item.PullScale(settings.maxLiftKg);
            Vector3 force = item.LimitPull(Vector3.ClampMagnitude(accel * mass, strength * Physics.gravity.magnitude));
            if (turn.IsOn)
            {
                // Pulled as a whole: a pull at the grab point would keep twisting it out of the rotation it is held at.
                body.AddForce(force, ForceMode.Force);
                turn.Apply(body, item.Rotatable.Preset, facing, Mathf.Min(1f, strength * holders / mass));
            }
            else
            {
                body.AddForceAtPosition(force, grabPoint, ForceMode.Force);
            }
            if (trace && Time.time - lastTrace > 0.5f)
            {
                lastTrace = Time.time;
                Debug.Log($"[GrabTrace] {owner} holds {item.DisplayName} ({mass} kg, {holders} holders): offset {offset} force {force} " +
                    $"kinematic {body.isKinematic} sleeping {body.IsSleeping()} velocity {body.linearVelocity} at {body.position}");
            }
        }

        /// <summary>Nobody holds on to what they stand on: the thread hangs on the doll itself, which would fly off with it.</summary>
        public static bool StandsOn(Transform feet, Rigidbody held)
        {
            const float radius = 0.2f;
            const float above = 0.4f;
            const float below = 0.3f;
            Vector3 from = feet.position + Vector3.up * above;
            int count = Physics.SphereCastNonAlloc(from, radius, Vector3.down, Under, above + below - radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                // Distance 0: beside the doll, not under it.
                if (Under[i].distance > 0f && Under[i].rigidbody == held)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
