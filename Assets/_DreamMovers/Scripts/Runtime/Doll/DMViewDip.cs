using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// How far the view sinks for a moment when this player's doll lifts something (more for something heavy) or lands.
    /// One soft dip, never a shake; none with "화면 움직임 줄이기". Only what is seen: aiming goes from the doll's eye.
    /// </summary>
    public class DMViewDip
    {
        readonly float liftDepth;
        readonly float landDepth;
        readonly float seconds;
        readonly float riseDepth;
        DMDoll doll;
        bool wasHolding;
        bool wasGrounded = true;
        float fallSpeed;
        float lastHeight;
        float depth;
        float pushed;
        float velocity;

        /// <param name="liftDepth">For something as heavy as one doll can lift (m).</param>
        /// <param name="landDepth">For the hardest landing (m).</param>
        /// <param name="riseDepth">How far down it starts when this player is up again (m).</param>
        public DMViewDip(float liftDepth, float landDepth, float seconds, float riseDepth = 0f)
        {
            this.riseDepth = riseDepth;
            this.liftDepth = liftDepth;
            this.landDepth = landDepth;
            this.seconds = seconds;
        }

        /// <summary>Every frame with the doll whose eyes the view is; how far down it is now (m).</summary>
        public float Step(DMDoll of, float deltaTime)
        {
            const float HardestFall = 7f;
            bool holding = of.Grab.HeldValuable != null;
            float height = of.transform.position.y;
            if (doll != of)
            {
                // A new doll: nothing happened yet. This player's own after another one: up again, from the floor.
                bool again = !ReferenceEquals(doll, null) && of.IsOwner;
                doll = of;
                wasHolding = holding;
                wasGrounded = true;
                pushed = velocity = 0f;
                depth = again && !DMSettings.Current.reduceMotion ? riseDepth : 0f;
                lastHeight = height;
            }
            if (holding && !wasHolding)
            {
                DMValuable item = of.Grab.HeldValuable;
                pushed = Mathf.Max(pushed, liftDepth * Mathf.Clamp01(item.MassKg / of.Grab.MaxLiftKg));
            }
            wasHolding = holding;
            bool grounded = of.IsGrounded;
            if (grounded && !wasGrounded && !of.IsHiding)
            {
                pushed = Mathf.Max(pushed, landDepth * Mathf.Clamp01(fallSpeed / HardestFall));
            }
            if (deltaTime > 0f)
            {
                fallSpeed = grounded ? 0f : Mathf.Max(0f, (lastHeight - height) / deltaTime);
            }
            wasGrounded = grounded;
            lastHeight = height;
            if (DMSettings.Current.reduceMotion)
            {
                pushed = 0f;
            }
            // Down quickly, back up slowly.
            depth = Mathf.SmoothDamp(depth, pushed, ref velocity, pushed > depth ? seconds * 0.25f : seconds, Mathf.Infinity, deltaTime);
            if (depth > pushed * 0.9f)
            {
                pushed = 0f;
            }
            return depth;
        }
    }
}
