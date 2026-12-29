using UnityEngine;

namespace DreamMovers
{
    /// <summary>Walks, jumps and falls the doll's capsule on its owner's machine, and says whether it stands on something.</summary>
    public class DMDollMover
    {
        /// <summary>A gap shorter than this between floor contacts (stairs, slopes) is not a jump or a fall.</summary>
        const float AirborneAfterSeconds = 0.15f;

        /// <summary>A load is felt over a moment, not from one frame to the next (share of the speed per second).</summary>
        const float LoadPerSecond = 1.5f;

        /// <summary>The highest step it walks up (m).</summary>
        const float Step = 0.3f;
        /// <summary>Under something low, where being lifted over a step would press its head against the edge.</summary>
        const float LowStep = 0.05f;

        static readonly Collider[] Around = new Collider[16];

        readonly CharacterController controller;
        readonly DMDollSettings settings;
        Vector3 velocity;
        float loaded = 1f;
        /// <summary>When it last stood on something (brief step-down gaps are not a fall).</summary>
        float lastOnGroundTime;
        float jumpAskedAt = float.NegativeInfinity;
        /// <summary>Off the ground by its own jump: no second one from the air.</summary>
        bool jumped;

        public DMDollMover(CharacterController controller, DMDollSettings settings)
        {
            this.controller = controller;
            this.settings = settings;
            controller.radius = DMDoll.Radius;
            controller.stepOffset = Step;
            controller.skinWidth = 0.02f;
            // A slow crouch at a high frame rate moves less than the default 1 mm per frame, which the controller drops.
            controller.minMoveDistance = 0f;
            Fit(false);
        }

        /// <summary>The capsule standing or crouched.</summary>
        public void Fit(bool crouched)
        {
            float height = crouched ? DMDoll.CrouchedHeight : DMDoll.StandingHeight;
            controller.height = height;
            controller.center = new Vector3(0f, height * 0.5f, 0f);
        }

        public void Stop()
        {
            velocity = Vector3.zero;
            jumpAskedAt = float.NegativeInfinity;
        }

        /// <summary>One frame of moving. True while it stands on something.</summary>
        /// <param name="load">How fast it still is under what it carries (1: carries nothing). Crouching is slow enough already.</param>
        public bool Move(DMDollInput input, bool crouched, float load = 1f)
        {
            loaded = Mathf.MoveTowards(loaded, load, LoadPerSecond * Time.deltaTime);
            float speed = crouched ? settings.crouchSpeed : (input.Sprint ? settings.sprintSpeed : settings.walkSpeed) * loaded;
            Vector3 wish = controller.transform.TransformDirection(new Vector3(input.Move.x, 0f, input.Move.y));
            wish = Vector3.ClampMagnitude(wish, 1f) * speed;
            if (input.Jump)
            {
                jumpAskedAt = Time.time;
            }
            bool onGround = controller.isGrounded;
            jumped &= !onGround;
            if (onGround)
            {
                velocity.x = wish.x;
                velocity.z = wish.z;
                velocity.y = -1f;
            }
            else
            {
                // A little steering in the air.
                Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
                flat = Vector3.MoveTowards(flat, wish, speed * settings.airControl * 4f * Time.deltaTime);
                velocity.x = flat.x;
                velocity.z = flat.z;
                velocity.y += Physics.gravity.y * Time.deltaTime;
            }
            // Pressed a moment too early or too late still counts: what the player meant, not what the frame saw.
            bool canJump = onGround || (!jumped && Time.time - lastOnGroundTime <= settings.jumpLateSeconds);
            if (canJump && !crouched && Time.time - jumpAskedAt <= settings.jumpEarlySeconds)
            {
                velocity.y = settings.jumpSpeed;
                jumped = true;
                jumpAskedAt = float.NegativeInfinity;
            }
            controller.stepOffset = crouched && IsLowAhead(wish) ? LowStep : Step;
            controller.Move(velocity * Time.deltaTime);
            DMCarousel.ShoveAside(controller);
            if (controller.isGrounded)
            {
                lastOnGroundTime = Time.time;
            }
            // isGrounded flickers on step-downs and slopes; a landing noise needs a real moment in the air.
            return controller.isGrounded || Time.time - lastOnGroundTime < AirborneAfterSeconds;
        }

        /// <summary>
        /// It fits in there as it is, but not lifted by a step: the controller tries the step first and then stays outside a
        /// desk it would go under.
        /// </summary>
        bool IsLowAhead(Vector3 wish)
        {
            Vector3 feet = controller.transform.position + Vector3.ClampMagnitude(wish, 1f) * DMDoll.Radius;
            return !FitsCrouched(feet + Vector3.up * Step) && FitsCrouched(feet + Vector3.up * LowStep);
        }

        bool FitsCrouched(Vector3 feet)
        {
            Transform doll = controller.transform;
            int found = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * DMDoll.Radius, feet + Vector3.up * (DMDoll.CrouchedHeight - DMDoll.Radius),
                DMDoll.Radius * 0.95f, Around, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < found; i++)
            {
                if (!Around[i].transform.IsChildOf(doll) && Around[i].attachedRigidbody == null)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>Room to stand up where it is.</summary>
        public bool HasHeadroom()
        {
            Transform doll = controller.transform;
            foreach (Collider hit in StandingRoom(doll.position))
            {
                if (!hit.transform.IsChildOf(doll) && hit.attachedRigidbody == null)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>A standing doll has room here (feet position); things that can be pushed away do not count.</summary>
        public static bool FitsAt(Vector3 feet)
        {
            foreach (Collider hit in StandingRoom(feet))
            {
                if (hit.attachedRigidbody == null)
                {
                    return false;
                }
            }
            return true;
        }

        static Collider[] StandingRoom(Vector3 feet)
        {
            Vector3 bottom = feet + Vector3.up * (DMDoll.Radius + 0.05f);
            Vector3 top = feet + Vector3.up * (DMDoll.StandingHeight - DMDoll.Radius);
            return Physics.OverlapCapsule(bottom, top, DMDoll.Radius * 0.95f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }
    }
}
