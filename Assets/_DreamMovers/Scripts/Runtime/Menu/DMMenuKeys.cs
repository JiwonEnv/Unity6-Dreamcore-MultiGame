using UnityEngine.InputSystem;

namespace DreamMovers
{
    /// <summary>What the keyboard and the gamepad mean in the menus, in one place. The doll's own keys are in <see cref="DMControls"/>.</summary>
    public static class DMMenuKeys
    {
        /// <summary>Whatever gets past the title.</summary>
        public static bool Any =>
            (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            || (Gamepad.current is Gamepad pad && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame));

        /// <summary>Esc or the pad's menu button: opens the pause screen, and goes back like <see cref="Back"/>.</summary>
        public static bool Pause =>
            (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);

        public static bool Back => Pause || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);

        /// <summary>1 for the next tab (E, the right shoulder), -1 for the one before (Q, the left shoulder), 0 for neither.</summary>
        public static int TabStep
        {
            get
            {
                Keyboard keyboard = Keyboard.current;
                Gamepad pad = Gamepad.current;
                bool next = (keyboard != null && keyboard.eKey.wasPressedThisFrame) || (pad != null && pad.rightShoulder.wasPressedThisFrame);
                bool before = (keyboard != null && keyboard.qKey.wasPressedThisFrame) || (pad != null && pad.leftShoulder.wasPressedThisFrame);
                return (next ? 1 : 0) - (before ? 1 : 0);
            }
        }

        /// <summary>An arrow key, the pad's cross or its left stick: someone chooses without the mouse.</summary>
        public static bool Moved
        {
            get
            {
                Keyboard keyboard = Keyboard.current;
                Gamepad pad = Gamepad.current;
                return (keyboard != null && (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame
                        || keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame))
                    || (pad != null && (pad.dpad.up.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame
                        || pad.dpad.left.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame
                        || pad.leftStick.up.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame
                        || pad.leftStick.left.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame));
            }
        }
    }
}
