using UnityEngine;
using UnityEngine.InputSystem;

namespace DreamMovers
{
    /// <summary>The keys while taking pictures: the doll's own, so they feel the same and follow the settings.</summary>
    public static class DMPhotoKeys
    {
        const float LookPerPixel = 0.1f;

        /// <summary>Someone caught has no doll that turned these on.</summary>
        public static void Enable()
        {
            DMControls.EnableForWaiting();
            DMControls.Sprint.Enable();
            DMControls.Grab.Enable();
            DMControls.HoldDistance.Enable();
        }

        public static DMPhotoInput Read(DMPhotoSettings settings)
        {
            var input = new DMPhotoInput
            {
                Move = DMControls.Move.ReadValue<Vector2>(),
                Look = DMLookInput.Read(LookPerPixel),
                Fast = DMControls.Sprint.IsPressed(),
                Zoom = Mathf.Clamp(DMControls.HoldDistance.ReadValue<float>(), -1f, 1f) * settings.zoomStep
            };
            if (DMLastInput.IsPad)
            {
                input.Rise = Side(DMControls.SlotNext, DMControls.SlotBack);
                input.Zoom = Gamepad.current != null ? Gamepad.current.dpad.y.ReadValue() * settings.zoomStep * 10f * Time.unscaledDeltaTime : 0f;
            }
            else
            {
                input.Rise = Side(DMControls.Jump, DMControls.Crouch);
            }
            return input;
        }

        public static bool Shoot => DMControls.Grab.WasPressedThisFrame();
        /// <summary>Only with a keyboard: a folder is of no use to someone on the sofa.</summary>
        public static bool OpenFolder => Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;

        /// <summary>One line for the bottom of the screen.</summary>
        public static string Hint()
        {
            string shoot = DMControls.KeyName(DMControls.Grab);
            string back = DMMenuKeys.BackName;
            if (DMLastInput.IsPad)
            {
                string up = DMControls.KeyName(DMControls.SlotNext);
                string down = DMControls.KeyName(DMControls.SlotBack);
                return DMText.With($"{shoot} 찍기    {up} {down} 위아래    {DMPadGlyphs.Of("<Gamepad>/dpad/up")} {DMPadGlyphs.Of("<Gamepad>/dpad/down")} 당기기    {back} 돌아가기");
            }
            return DMText.With($"{shoot} 찍기    {DMControls.KeyName(DMControls.Jump)} {DMControls.KeyName(DMControls.Crouch)} 위아래    휠 당기기    {back} 돌아가기");
        }

        static float Side(InputAction plus, InputAction minus) => (plus.IsPressed() ? 1f : 0f) - (minus.IsPressed() ? 1f : 0f);
    }
}
