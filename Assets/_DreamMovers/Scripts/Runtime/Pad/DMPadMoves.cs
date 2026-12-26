using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// What a gamepad does otherwise than a keyboard, because a thumb cannot hold a button and steer: sprint goes on until
    /// the stick comes back, crouch stays until it is pressed again, and going along the pocket repeats while held.
    /// </summary>
    public class DMPadMoves
    {
        readonly DMLatchedMoves latched = new DMLatchedMoves();
        float nextStep;

        /// <summary>The doll's own posture counts again (a menu closed, a wardrobe left).</summary>
        public void Begin(bool crouched) => latched.Begin(crouched);

        /// <summary>Every frame while a gamepad is used.</summary>
        public void Step(ref DMDollInput input)
        {
            latched.Step(ref input, DMControls.Sprint.WasPressedThisFrame(), DMControls.Crouch.WasPressedThisFrame() && !DMWheel.IsOpen, true, true);
            // The same buttons turn the pages of an open wheel.
            input.Turn = DMWheel.IsOpen ? 0 : Along();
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
