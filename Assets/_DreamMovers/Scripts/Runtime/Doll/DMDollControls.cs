using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The owner's keys and mouse, or gamepad, as one <see cref="DMDollInput"/> a frame, from the shared, rebindable
    /// <see cref="DMControls"/> (so key changes apply at once).
    /// </summary>
    public class DMDollControls
    {
        readonly DMDollSettings settings;
        readonly DMDoll doll;
        readonly DMPadMoves pad = new DMPadMoves();
        readonly DMLatchedMoves keys = new DMLatchedMoves();
        readonly DMLatchedGrab grab = new DMLatchedGrab();
        bool open;
        /// <summary>Input reached the doll last frame; when a menu or alt-tab cuts it off, held buttons are let go once.</summary>
        bool wasLive;

        bool wasPad;

        public DMDollControls(DMDoll doll, DMDollSettings settings)
        {
            this.doll = doll;
            this.settings = settings;
        }

        public void Open()
        {
            DMControls.Map.Enable();
            open = true;
        }

        public void Close()
        {
            if (open)
            {
                DMControls.Map.Disable();
                open = false;
            }
        }

        /// <summary>crouched: how the doll is now, kept while no input comes in.</summary>
        public DMDollInput Read(bool crouched)
        {
            // The mouse alone does not say it: taking pictures has it, too, for the camera.
            if (!open || !DMControls.Map.enabled || !Application.isFocused || Cursor.lockState != CursorLockMode.Locked || DMOutGameUI.BlocksGameInput)
            {
                // The release of a held grab never arrives once input stops (pause menu, alt-tab): let go here.
                bool cutOff = wasLive;
                wasLive = false;
                // Posture stays as it was (a menu must not stand the doll up and give it away).
                return new DMDollInput { GrabReleased = cutOff, GrabCancelled = cutOff, Crouch = crouched };
            }
            if (!wasLive)
            {
                // The button that closed the menu is not meant for the doll: from the next frame on.
                wasLive = true;
                pad.Begin(crouched);
                keys.Begin(crouched);
                return new DMDollInput { Crouch = crouched };
            }
            if (wasPad != DMLastInput.IsPad)
            {
                wasPad = DMLastInput.IsPad;
                pad.Begin(crouched);
                keys.Begin(crouched);
            }
            var input = new DMDollInput
            {
                Move = DMControls.Move.ReadValue<Vector2>(),
                // With the wheel open it picks on that.
                Look = DMWheel.IsOpen ? Vector2.zero : DMLookInput.Mouse(settings.lookSensitivity) + DMAimHelp.Help(doll, DMLookInput.Stick(), Time.unscaledDeltaTime),
                Jump = DMControls.Jump.WasPressedThisFrame(),
                Sprint = DMControls.Sprint.IsPressed(),
                Crouch = DMControls.Crouch.IsPressed(),
                GrabPressed = DMControls.Grab.WasPressedThisFrame(),
                GrabReleased = DMControls.Grab.WasReleasedThisFrame(),
                HoldDistance = DMControls.HoldDistance.ReadValue<float>(),
                Interact = DMControls.Interact.WasPressedThisFrame(),
                Rotate = DMControls.Rotate.IsPressed(),
                UseSlot = DMControls.UseFirst.WasPressedThisFrame() ? 1 : DMControls.UseSecond.WasPressedThisFrame() ? 2 : 0,
                Pocket = PocketKey(),
                ThrowPressed = DMControls.Throw.WasPressedThisFrame(),
                ThrowReleased = DMControls.Throw.WasReleasedThisFrame(),
                Point = DMControls.Point.WasPressedThisFrame(),
                Drop = DMControls.Drop.WasPressedThisFrame()
            };
            if (wasPad)
            {
                pad.Step(ref input);
                input.Point = DMControls.Rotate.WasPressedThisFrame() && !doll.Grab.CanRotateHeld;
            }
            else
            {
                DMSettings player = DMSettings.Current;
                keys.Step(ref input, DMControls.Sprint.WasPressedThisFrame(), DMControls.Crouch.WasPressedThisFrame(), player.sprintToggle, player.crouchToggle);
            }
            if (DMSettings.Current.grabToggle)
            {
                grab.Step(ref input, doll.Grab.HeldTool != null, doll.Grab.HeldValuable != null);
            }
            return input;
        }

        static int PocketKey()
        {
            for (int i = 0; i < DMControls.PocketKeys; i++)
            {
                if (DMControls.Pocket(i).WasPressedThisFrame())
                {
                    return i + 1;
                }
            }
            return 0;
        }
    }
}
