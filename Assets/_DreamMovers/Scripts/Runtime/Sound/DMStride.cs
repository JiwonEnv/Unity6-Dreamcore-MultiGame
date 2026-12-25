using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Counts footsteps from how far something walked. Every machine measures the position it sees, so steps need no
    /// messages and fit what is on its screen.
    /// </summary>
    public class DMStride
    {
        /// <summary>Further than this in one frame is a teleport, not walking (m).</summary>
        const float Teleport = 1.5f;

        readonly float stride;
        Vector3 last;
        float walked;
        bool started;

        /// <summary>Flat speed, smoothed: positions from the network come in steps (m/s).</summary>
        public float Speed { get; private set; }

        /// <summary>How far into the next step, 0..1.</summary>
        public float Phase => walked / stride;

        public DMStride(float strideMeters) => stride = Mathf.Max(0.1f, strideMeters);

        /// <summary>Every frame. True when a foot comes down.</summary>
        public bool Step(Vector3 position, float deltaTime)
        {
            Vector3 moved = position - last;
            moved.y = 0f;
            last = position;
            if (!started || deltaTime <= 0f || moved.magnitude > Teleport)
            {
                started = true;
                Speed = 0f;
                walked = 0f;
                return false;
            }
            Speed = Mathf.Lerp(Speed, moved.magnitude / deltaTime, 1f - Mathf.Exp(-10f * deltaTime));
            walked += moved.magnitude;
            if (walked < stride)
            {
                return false;
            }
            walked %= stride;
            return true;
        }
    }
}
