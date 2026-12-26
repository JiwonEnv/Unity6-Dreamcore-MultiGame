using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// What a gamepad does otherwise than a keyboard, because a thumb cannot hold a button and steer: sprint goes on until
    /// the stick comes back, crouch stays until it is pressed again, and going along the pocket repeats while held.
    /// </summary>
    public class DMPadMoves
    {
        const float Standing = 0.5f;

        bool sprinting;
        bool crouching;
        float nextStep;

        /// <summary>The doll's own posture counts again (a menu closed, a wardrobe left).</summary>
        public void Begin(bool crouched)
        {
            crouching = crouched;
            sprinting = false;
        }

        /// <summary>Every frame while a gamepad is used.</summary>
        public void Step(ref DMDollInput input)
        {
            if (DMControls.Sprint.WasPressedThisFrame())
            {
                sprinting = !sprinting;
                crouching &= !sprinting;
            }
            sprinting &= input.Move.magnitude > Standing;
            if (DMControls.Crouch.WasPressedThisFrame() && !DMEmoteWheel.IsOpen)
            {
                crouching = !crouching;
                sprinting = false;
            }
            input.Sprint = sprinting;
            input.Crouch = crouching;
            input.Turn = Along();
        }

        /// <summary>1 or -1 when it goes on by one now.</summary>
        int Along()
        {
            int side = (DMControls.SlotNext.IsPressed() ? 1 : 0) - (DMControls.SlotBack.IsPressed() ? 1 : 0);
            if (side == 0)
            {
                return 0;
            }
            DMPadSettings pad = DMPadSettings.Current;
            if (DMControls.SlotNext.WasPressedThisFrame() || DMControls.SlotBack.WasPressedThisFrame())
            {
                nextStep = Time.unscaledTime + pad.repeatAfter;
                return side;
            }
            if (Time.unscaledTime < nextStep)
            {
                return 0;
            }
            nextStep = Time.unscaledTime + pad.repeatEvery;
            return side;
        }
    }
}
