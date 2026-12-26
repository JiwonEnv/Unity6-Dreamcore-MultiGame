using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;

namespace DreamMovers
{
    /// <summary>
    /// What the player touched last: keyboard and mouse, or a gamepad. The key hints, the mouse pointer and the menus go by
    /// it. A pad lying on the desk changes nothing: only a button, or a stick pushed well out, counts.
    /// </summary>
    public static class DMLastInput
    {
        const float StickPushed = 0.4f;
        const float MouseMoved = 3f;

        /// <summary>The gamepad was touched last.</summary>
        public static bool IsPad { get; private set; }

        /// <summary>When that last changed (unscaled time).</summary>
        public static float Since { get; private set; }

        /// <summary>The other one is used now.</summary>
        public static event Action Changed;

        /// <summary>The gamepad being played with is gone: unplugged, or out of battery.</summary>
        public static event Action PadLost;

        /// <summary>The buttons are drawn with the PlayStation's signs.</summary>
        public static bool IsPlayStation => DMSettings.Current.padLook == DMPadLook.PlayStation
            || (DMSettings.Current.padLook == DMPadLook.Auto && Gamepad.current is DualShockGamepad);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // -dmpad (dev builds): the hints and menus as with a gamepad, for pictures of them.
            IsPad = DMArgs.Has("dmpad");
            Since = 0f;
            Changed = null;
            PadLost = null;
            InputSystem.onAfterUpdate -= Look;
            InputSystem.onAfterUpdate += Look;
            InputSystem.onDeviceChange -= OnDevice;
            InputSystem.onDeviceChange += OnDevice;
        }

        /// <summary>Says which one is used, as if it was just touched.</summary>
        public static void Use(bool pad)
        {
            if (IsPad == pad)
            {
                return;
            }
            IsPad = pad;
            Since = Time.unscaledTime;
            Changed?.Invoke();
        }

        static void Look()
        {
            if (!Application.isPlaying)
            {
                return;
            }
            if (IsPad ? KeyboardTouched() : PadTouched())
            {
                Use(!IsPad);
            }
        }

        static bool PadTouched()
        {
            Gamepad pad = Gamepad.current;
            if (pad == null || !pad.wasUpdatedThisFrame)
            {
                return false;
            }
            if (pad.leftStick.ReadValue().magnitude > StickPushed || pad.rightStick.ReadValue().magnitude > StickPushed)
            {
                return true;
            }
            foreach (InputControl control in pad.allControls)
            {
                if (control is ButtonControl { wasPressedThisFrame: true })
                {
                    return true;
                }
            }
            return false;
        }

        static bool KeyboardTouched()
        {
            Mouse mouse = Mouse.current;
            return (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                || (mouse != null && (mouse.delta.ReadValue().magnitude > MouseMoved || mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame));
        }

        static void OnDevice(InputDevice device, InputDeviceChange change)
        {
            if (device is Gamepad && IsPad && (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected))
            {
                Use(false);
                PadLost?.Invoke();
            }
        }
    }
}
