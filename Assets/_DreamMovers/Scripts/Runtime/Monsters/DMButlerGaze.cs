using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Where the butler looks and how it turns there: the head first, the body after it, both with a top speed and a soft
    /// start and stop. It stares at one spot, sweeps around on the spot, or glances to the sides as it walks. Server only;
    /// the numbers are in <see cref="DMButlerProfile"/>.
    /// </summary>
    public class DMButlerGaze
    {
        readonly DMButlerProfile profile;
        float headVelocity;
        float bodyVelocity;
        /// <summary>Ahead, one side, ahead, the other side.</summary>
        int glanceStep;
        float glanceLeft;
        float glanceSide = 1f;
        /// <summary>Glance target, -1..1 of the widest it looks now.</summary>
        float glance;
        /// <summary>Which way "ahead" is while it looks around on one spot.</summary>
        float sweepFrom;
        bool sweeping;

        public DMButlerGaze(DMButlerProfile profile) => this.profile = profile;

        /// <summary>What it stares at; null: straight ahead with a glance to the sides.</summary>
        public Vector3? Staring { get; set; }

        /// <summary>The head against the body, degrees (left is negative).</summary>
        public float HeadYaw { get; private set; }

        /// <summary>The head has all but stopped turning.</summary>
        public bool HeadResting => Mathf.Abs(headVelocity) < 1f;

        /// <summary>Straight ahead at once, the glances from the start.</summary>
        public void LookAhead()
        {
            Hold();
            Staring = null;
            sweeping = false;
            HeadYaw = 0f;
            RestartGlance(1f);
        }

        /// <summary>Something else turns the body now: stop where it is.</summary>
        public void Hold() => headVelocity = bodyVelocity = 0f;

        /// <summary>wait: how long it looks straight ahead first (s).</summary>
        public void RestartGlance(float wait)
        {
            glanceStep = 0;
            glance = 0f;
            glanceLeft = wait;
            glanceSide = Random.value < 0.5f ? -1f : 1f;
        }

        /// <summary>Standing on a spot: look around it, wider than on a walk, the body coming along.</summary>
        public void Sweep(float bodyYaw)
        {
            if (!sweeping)
            {
                sweeping = true;
                sweepFrom = bodyYaw + HeadYaw;
                RestartGlance(0.3f);
            }
        }

        public void StopSweeping() => sweeping = false;

        /// <summary>
        /// Turns the head to what it looks at and the body to where it walks (or, standing, after the head); the head's top
        /// speed is higher, so it leads. going: the flat way it walks, null when standing. boost: more is quicker.
        /// Returns how much of its walking speed to use: it does not slide sideways while the body still turns.
        /// </summary>
        public float Turn(Transform bodyTransform, Vector3? going, float boost, float deltaTime)
        {
            float body = bodyTransform.eulerAngles.y;
            float ahead = going.HasValue ? YawOf(going.Value) : body;
            float gaze;
            Vector3 toward = Staring.HasValue ? Staring.Value - bodyTransform.position : Vector3.zero;
            toward.y = 0f;
            if (toward.sqrMagnitude > 0.04f)
            {
                gaze = YawOf(toward);
            }
            else
            {
                UpdateGlance(deltaTime);
                gaze = sweeping ? sweepFrom + glance * profile.sweepAngle : ahead + glance * profile.glanceAngle;
            }
            // Standing, only a look well to the side brings the body along (a glance on patrol does not).
            bool follows = !going.HasValue && (Staring.HasValue || sweeping) && Mathf.Abs(Mathf.DeltaAngle(body, gaze)) > 8f;
            body = Mathf.SmoothDampAngle(body, follows ? gaze : ahead, ref bodyVelocity, profile.bodyTurnSmooth / boost, profile.bodyTurnSpeed * boost, deltaTime);
            bodyTransform.rotation = Quaternion.Euler(0f, body, 0f);
            float wanted = Mathf.Clamp(Mathf.DeltaAngle(body, gaze), -profile.headLimit, profile.headLimit);
            HeadYaw = Mathf.SmoothDamp(HeadYaw, wanted, ref headVelocity, profile.headTurnSmooth / boost, profile.headTurnSpeed * boost, deltaTime);
            float off = Mathf.Abs(Mathf.DeltaAngle(body, ahead));
            return Mathf.Lerp(1f, 0.3f, Mathf.InverseLerp(35f, 110f, off));
        }

        /// <summary>
        /// Ahead, one side, ahead, the other side, never quite as far or as long as the last time. Which side comes first
        /// changes too, so it cannot be timed like a clock, yet both sides get their turn.
        /// </summary>
        void UpdateGlance(float deltaTime)
        {
            glanceLeft -= deltaTime;
            if (glanceLeft > 0f)
            {
                return;
            }
            glanceStep = (glanceStep + 1) % 4;
            if (glanceStep == 0)
            {
                glanceSide = Random.value < 0.5f ? -1f : 1f;
            }
            glance = glanceStep == 1 ? glanceSide : glanceStep == 3 ? -glanceSide : 0f;
            glance *= Random.Range(0.78f, 1f);
            glanceLeft = Random.Range(profile.glanceHoldSeconds.x, profile.glanceHoldSeconds.y);
        }

        static float YawOf(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
    }
}
