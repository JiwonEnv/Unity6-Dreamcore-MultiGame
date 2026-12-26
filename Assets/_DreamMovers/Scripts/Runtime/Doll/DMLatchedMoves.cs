using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Sprint and crouch without holding a key down: sprint goes on until the doll stops, crouch until it is pressed again.
    /// Always so on a gamepad, on the keyboard when the player asked for it.
    /// </summary>
    public class DMLatchedMoves
    {
        const float Standing = 0.5f;

        bool sprinting;
        bool crouching;

        /// <summary>The doll's own posture counts again (a menu closed, a wardrobe left).</summary>
        public void Begin(bool crouched)
        {
            crouching = crouched;
            sprinting = false;
        }

        /// <summary>Every frame. Each of the two only when it is latched; the other stays as it is read.</summary>
        public void Step(ref DMDollInput input, bool sprintPressed, bool crouchPressed, bool latchSprint, bool latchCrouch)
        {
            if (latchSprint)
            {
                if (sprintPressed)
                {
                    sprinting = !sprinting;
                    crouching &= !sprinting;
                }
                sprinting &= input.Move.magnitude > Standing;
            }
            if (latchCrouch)
            {
                if (crouchPressed)
                {
                    crouching = !crouching;
                    sprinting = false;
                }
                input.Crouch = crouching;
            }
            if (latchSprint)
            {
                input.Sprint = sprinting;
            }
        }
    }
}
