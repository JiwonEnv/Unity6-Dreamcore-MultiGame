using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Takes the view through the doors when this player's doll climbs into a wardrobe or out of it: the doll is there at
    /// once, its player's eyes follow and turn around on the way. Straight there with "화면 움직임 줄이기".
    /// </summary>
    public class DMHidingView
    {
        readonly float seconds;
        DMDoll doll;
        int passed;
        /// <summary>1 where it came from, 0 there.</summary>
        float left;
        Vector3 off;
        float offYaw;
        float offPitch;
        Vector3 shownAt;
        Quaternion shown;

        /// <summary>On the way: not where the doll is yet.</summary>
        public bool IsMoving => left > 0f;

        public DMHidingView(float seconds) => this.seconds = seconds;

        /// <summary>Every frame with where the doll looks from; changes it to where the view is.</summary>
        public void Step(DMDoll of, ref Vector3 position, ref Quaternion rotation, float deltaTime)
        {
            if (doll != of)
            {
                doll = of;
                passed = of.TimesThroughDoors;
                left = 0f;
            }
            else if (passed != of.TimesThroughDoors)
            {
                passed = of.TimesThroughDoors;
                left = seconds > 0f && !DMSettings.Current.reduceMotion ? 1f : 0f;
                off = shownAt - position;
                offYaw = Mathf.DeltaAngle(rotation.eulerAngles.y, shown.eulerAngles.y);
                offPitch = Mathf.DeltaAngle(rotation.eulerAngles.x, shown.eulerAngles.x);
            }
            if (left > 0f)
            {
                left = Mathf.Max(0f, left - deltaTime / seconds);
                float behind = Mathf.SmoothStep(0f, 1f, left);
                position += off * behind;
                // Each on its own: half a turn must go around, not over the top.
                Vector3 angles = rotation.eulerAngles;
                rotation = Quaternion.Euler(angles.x + offPitch * behind, angles.y + offYaw * behind, 0f);
            }
            shownAt = position;
            shown = rotation;
        }
    }
}
