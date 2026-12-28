using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Measures how hard this object hits things (server only) and passes it to the parts beside it: first
    /// <see cref="DMBreakable"/> decides whether it cracks, then <see cref="DMBumpNoise"/> makes the sound (louder for a
    /// crack), then whoever carries it feels it on the thread, then the crack happens. Either part may be missing. One place for this keeps their order and the
    /// "just spawned" grace the same for every object.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public class DMImpactSensor : NetworkBehaviour
    {
        // Settling into place after spawning produces small hits that should not count.
        const float GraceSeconds = 1f;
        /// <summary>Between two bumps the holders are told of (s), so that dragging along a wall does not flood the network.</summary>
        const float FeltEverySeconds = 0.1f;

        DMValuable item;
        DMBreakable breakable;
        DMBumpNoise bumpNoise;
        float hitsEnabledTime;
        float lastFelt = -10f;

        void Awake()
        {
            item = GetComponent<DMValuable>();
            breakable = GetComponent<DMBreakable>();
            bumpNoise = GetComponent<DMBumpNoise>();
        }

        public override void OnNetworkSpawn() => hitsEnabledTime = Time.time + GraceSeconds;

        void OnCollisionEnter(Collision collision)
        {
            if (!IsSpawned || !IsServer || Time.time < hitsEnabledTime || collision.contactCount == 0)
            {
                return;
            }
            ContactPoint contact = collision.GetContact(0);
            // Relative velocity before the hit, along the contact normal.
            Take(Mathf.Abs(Vector3.Dot(collision.relativeVelocity, contact.normal)), contact.point);
        }

        /// <summary>Server: something without a body of its own (a swung weapon) knocked it this hard (m/s). Counts like a collision.</summary>
        public void ServerKnock(float speed, Vector3 point)
        {
            if (IsSpawned && IsServer && Time.time >= hitsEnabledTime)
            {
                Take(speed, point);
            }
        }

        void Take(float speed, Vector3 point)
        {
            // One collision usually reports several contacts over a few frames: right after a crack nothing counts.
            if (breakable != null && breakable.JustCracked)
            {
                return;
            }
            bool cracks = breakable != null && breakable.WouldCrack(speed) && !breakable.TakeOnPadding();
            if (bumpNoise != null)
            {
                bumpNoise.Report(speed, point, cracks);
            }
            TellHolders(speed, cracks);
            if (cracks)
            {
                breakable.ServerCrack(speed, point);
            }
        }

        /// <summary>Measured against what would crack it, so that a near miss is felt as one.</summary>
        void TellHolders(float speed, bool cracks)
        {
            if (item == null || item.NumHolders == 0 || item is IDMHandTool || (!cracks && Time.time - lastFelt < FeltEverySeconds))
            {
                return;
            }
            lastFelt = Time.time;
            float cracksAt = breakable != null ? breakable.CrackSpeed * breakable.Cushion : bumpNoise != null ? bumpNoise.Preset.loudSpeed : 0f;
            if (cracksAt > 0f)
            {
                DMRoundEffects.Bumped(item, speed / cracksAt, cracks);
            }
        }
    }
}
