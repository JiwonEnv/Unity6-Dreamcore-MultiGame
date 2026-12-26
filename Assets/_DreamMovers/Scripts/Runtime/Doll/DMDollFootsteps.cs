using UnityEngine;

namespace DreamMovers
{
    /// <summary>Server: how fast the doll really goes, from its synced position, and the steps monsters hear from it.</summary>
    public class DMDollFootsteps
    {
        /// <summary>The server sees a jump this big in one frame only from a teleport (wardrobe exit, respawn), not from running.</summary>
        const float TeleportJumpMeters = 1.5f;

        readonly DMDoll doll;
        readonly DMDollSettings settings;
        Vector3 lastPosition;
        float nextStepIn;

        /// <summary>Horizontal, m/s.</summary>
        public float Speed { get; private set; }

        public DMDollFootsteps(DMDoll doll, DMDollSettings settings)
        {
            this.doll = doll;
            this.settings = settings;
        }

        public void StartAt(Vector3 position) => lastPosition = position;

        public void Update(float deltaTime)
        {
            Vector3 position = doll.transform.position;
            Vector3 delta = position - lastPosition;
            lastPosition = position;
            delta.y = 0f;
            if (delta.magnitude > TeleportJumpMeters)
            {
                // Teleported (out of a wardrobe, revived): not footsteps.
                Speed = 0f;
                return;
            }
            float measured = deltaTime > 0f ? delta.magnitude / deltaTime : 0f;
            // Smoothed: owner updates arrive in steps, not every frame.
            Speed = Mathf.Lerp(Speed, measured, 1f - Mathf.Exp(-deltaTime * 8f));
            bool onFeet = !doll.IsCrouched && doll.IsGrounded && !doll.IsHiding;
            // Slower under a load, but a run is still a run.
            float load = doll.Grab.WalkScale;
            bool sprinting = onFeet && Speed > (settings.walkSpeed + 0.3f) * load;
            // Faster than a crouch: a crouched doll (1.5 m/s) never gets here, a walking one (3.3 m/s) does.
            bool walking = onFeet && Speed > (settings.crouchSpeed + 0.5f) * load;
            nextStepIn -= deltaTime;
            if ((sprinting || walking) && nextStepIn <= 0f)
            {
                nextStepIn = sprinting ? settings.sprintStepSeconds : settings.walkStepSeconds;
                DMNoise.Report(position, (sprinting ? settings.sprintNoiseRadius : settings.walkNoiseRadius) * doll.FootstepScale, doll.gameObject, DMNoiseKind.Footstep);
            }
        }
    }
}
