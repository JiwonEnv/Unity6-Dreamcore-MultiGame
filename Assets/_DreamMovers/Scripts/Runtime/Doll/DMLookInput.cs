using UnityEngine;

namespace DreamMovers
{
    /// <summary>Looking around in degrees this frame, by mouse and by stick, with the player's sensitivity and Y direction of each. For the doll and for whoever waits as a cotton ball.</summary>
    public static class DMLookInput
    {
        /// <param name="degreesPerPixel">Before the player's own sensitivity (<see cref="DMDollSettings.lookSensitivity"/>).</param>
        /// <returns>x = right, y = up.</returns>
        public static Vector2 Read(float degreesPerPixel) => Mouse(degreesPerPixel) + Stick();

        /// <summary>The stick turns by time, not by distance: a little push for aiming, all the way for turning round.</summary>
        public static Vector2 Stick()
        {
            Vector2 push = DMControls.LookStick.ReadValue<Vector2>();
            float far = Mathf.Min(push.magnitude, 1f);
            if (far <= 0f)
            {
                return Vector2.zero;
            }
            DMSettings player = DMSettings.Current;
            DMPadSettings pad = DMPadSettings.Current;
            // A long frame must not throw the view round.
            float seconds = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            Vector2 look = Vector2.Scale(push.normalized, pad.turnSpeed) * (Mathf.Pow(far, pad.curve) * player.padSensitivity * seconds);
            if (player.padInvertY)
            {
                look.y = -look.y;
            }
            return look;
        }

        public static Vector2 Mouse(float degreesPerPixel)
        {
            DMSettings player = DMSettings.Current;
            Vector2 look = DMControls.Look.ReadValue<Vector2>() * (degreesPerPixel * player.mouseSensitivity);
            if (player.invertY)
            {
                look.y = -look.y;
            }
            return look;
        }
    }
}
