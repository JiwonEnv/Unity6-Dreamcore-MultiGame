using UnityEngine;

namespace DreamMovers
{
    /// <summary>Which way a caught player looks at their cotton ball: starts the way the doll was facing, then the mouse turns it.</summary>
    public class DMBallView
    {
        readonly float startPitch;
        readonly float lowest;
        readonly float highest;
        DMCottonBall ball;
        float yaw;
        float pitch;

        /// <param name="lowest">Degrees; negative looks up from under the ball.</param>
        public DMBallView(float startPitch, float lowest, float highest)
        {
            this.startPitch = startPitch;
            this.lowest = lowest;
            this.highest = highest;
        }

        /// <summary>Every frame: where to look from, after turning by look (degrees, y = up).</summary>
        public Quaternion Turn(DMCottonBall followed, Vector2 look)
        {
            if (ball != followed)
            {
                ball = followed;
                yaw = followed.FacingYaw;
                pitch = startPitch;
            }
            yaw = Mathf.Repeat(yaw + look.x, 360f);
            pitch = Mathf.Clamp(pitch - look.y, lowest, highest);
            return Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}
