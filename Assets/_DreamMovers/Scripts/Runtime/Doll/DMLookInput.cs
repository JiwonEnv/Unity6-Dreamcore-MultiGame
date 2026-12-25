using UnityEngine;

namespace DreamMovers
{
    /// <summary>Mouse look in degrees this frame, with the player's sensitivity and Y direction. For the doll and for whoever waits as a cotton ball.</summary>
    public static class DMLookInput
    {
        /// <param name="degreesPerPixel">Before the player's own sensitivity (<see cref="DMDollSettings.lookSensitivity"/>).</param>
        /// <returns>x = right, y = up.</returns>
        public static Vector2 Read(float degreesPerPixel)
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
