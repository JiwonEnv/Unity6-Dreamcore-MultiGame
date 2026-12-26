using UnityEngine;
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

        /// <summary>Enter: the wardrobe is done.</summary>
        public static bool Enter => Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame);

        /// <summary>One step with the arrow keys, WASD, the cross or the left stick: x to the right, y up.</summary>
        public static Vector2Int Step
        {
            get
            {
                Keyboard keyboard = Keyboard.current;
                Gamepad pad = Gamepad.current;
                bool left = keyboard != null && (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame);
                bool right = keyboard != null && (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame);
                bool up = keyboard != null && (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame);
                bool down = keyboard != null && (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame);
                if (pad != null)
                {
                    left |= pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame;
                    right |= pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame;
                    up |= pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame;
                    down |= pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame;
                }
                return new Vector2Int((right ? 1 : 0) - (left ? 1 : 0), (up ? 1 : 0) - (down ? 1 : 0));
            }
        }

        /// <summary>The triggers, for tabs inside a tab: 1 for the next, -1 for the one before.</summary>
        public static int InnerTabStep => Gamepad.current is Gamepad pad ? (pad.rightTrigger.wasPressedThisFrame ? 1 : 0) - (pad.leftTrigger.wasPressedThisFrame ? 1 : 0) : 0;

        /// <summary>How far the right stick is pushed up: it moves long texts.</summary>
        public static float Scroll => Gamepad.current != null ? Gamepad.current.rightStick.ReadValue().y : 0f;

        // As the player reads them, by the device in use.
        public static string BackName => DMLastInput.IsPad ? DMPadGlyphs.Of("<Gamepad>/buttonEast") : "Esc";
        public static string PauseName => DMLastInput.IsPad ? DMPadGlyphs.Of("<Gamepad>/start") : "Esc";
        public static string BeforeName => DMLastInput.IsPad ? DMPadGlyphs.Of("<Gamepad>/leftShoulder") : "Q";
        public static string NextName => DMLastInput.IsPad ? DMPadGlyphs.Of("<Gamepad>/rightShoulder") : "E";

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
    }
}
