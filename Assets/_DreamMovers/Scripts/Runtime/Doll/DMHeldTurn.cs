using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Server: an item its holder has turned keeps that side toward them, wherever they walk, until it is let go
    /// (<see cref="DMGrab"/>). Before the first turn it just hangs on the thread.
    /// </summary>
    public class DMHeldTurn
    {
        /// <summary>As its holder sees it.</summary>
        Quaternion rotation;

        public bool IsOn { get; private set; }

        /// <summary>From how it hangs now.</summary>
        public void Start(Quaternion facing, Quaternion now)
        {
            rotation = Quaternion.Inverse(facing) * now;
            IsOn = true;
        }

        public void Stop() => IsOn = false;

        /// <summary>The side facing the holder follows the mouse: right turns it right, up rolls it up.</summary>
        public void By(Vector2 degrees) => rotation = Quaternion.AngleAxis(-degrees.x, Vector3.up) * Quaternion.AngleAxis(degrees.y, Vector3.right) * rotation;

        /// <summary>A capped, damped turn toward the rotation it is held at.</summary>
        /// <param name="strength">0..1: too heavy to lift alone also turns slowly alone.</param>
        public void Apply(Rigidbody body, DMRotatePreset preset, Quaternion facing, float strength)
        {
            Quaternion delta = facing * rotation * Quaternion.Inverse(body.rotation);
            if (delta.w < 0f)
            {
                delta = new Quaternion(-delta.x, -delta.y, -delta.z, -delta.w);
            }
            delta.ToAngleAxis(out float degrees, out Vector3 axis);
            Vector3 error = degrees < 0.01f ? Vector3.zero : axis * (degrees * Mathf.Deg2Rad);
            float w = preset.frequency;
            Vector3 accel = error * (w * w) - body.angularVelocity * (2f * preset.dampingRatio * w);
            body.AddTorque(Vector3.ClampMagnitude(accel, preset.maxAcceleration * strength), ForceMode.Acceleration);
        }
    }
}
