using UnityEngine;

namespace DreamMovers
{
    /// <summary>The last thing one player said with the wheel.</summary>
    public class DMSaid
    {
        public ulong Who { get; }
        /// <summary>In the language of the player who reads it.</summary>
        public string Words { get; }
        public float At { get; } = Time.time;

        public DMSaid(ulong who, string words)
        {
            Who = who;
            Words = words;
        }

        /// <summary>Where they are now: over the doll's head, or over the ball it has become. False when they are nowhere to be seen.</summary>
        public bool TryGetHead(out Vector3 head)
        {
            const float overHead = 0.55f;
            DMDoll doll = DMDoll.ForClient(Who);
            DMCottonBall ball = doll == null ? DMCottonBall.ForClient(Who) : null;
            head = doll != null ? doll.transform.position + Vector3.up * (doll.Height + overHead) : ball != null ? ball.transform.position + Vector3.up * overHead : default;
            return doll != null || ball != null;
        }
    }
}
