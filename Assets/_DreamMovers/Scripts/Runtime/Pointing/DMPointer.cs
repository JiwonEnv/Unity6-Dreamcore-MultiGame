using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: points something out to everybody. One mark a player, the newest; it is only looks and sound, and monsters do not
    /// notice it. The marks are drawn by <see cref="DMPointMarks"/>. Numbers in <see cref="DMPointSettings"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMDoll))]
    public class DMPointer : NetworkBehaviour
    {
        /// <summary>Two messages sent apart may come in this much closer (s).</summary>
        const float Slack = 0.2f;

        [Tooltip("거리와 시간. 숫자는 이 에셋에서 바꾼다.")]
        [SerializeField] DMPointSettings settings;

        DMDoll doll;
        DMPointed pointed;
        float lastPointed = float.NegativeInfinity;

        public DMPointSettings Settings => settings;

        /// <summary>On every machine: what this player points at now, or null.</summary>
        public DMPointed Pointed
        {
            get
            {
                if (pointed != null && (pointed.IsGone || Time.time - pointed.StartedAt >= settings.seconds))
                {
                    pointed = null;
                }
                return pointed;
            }
        }

        void Awake() => doll = GetComponent<DMDoll>();

        public override void OnNetworkDespawn() => pointed = null;

        /// <summary>Owner, every frame.</summary>
        public void Step(in DMDollInput input)
        {
            if (!input.Point || !settings.enabled || Time.time - lastPointed < settings.cooldown)
            {
                return;
            }
            if (DMPointed.Look(doll.EyePosition, doll.ViewRotation * Vector3.forward, settings, transform, out Vector3 at, out NetworkObject target))
            {
                lastPointed = Time.time;
                PointRpc(at, target != null ? new NetworkObjectReference(target) : default, target != null);
            }
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Owner)]
        void PointRpc(Vector3 at, NetworkObjectReference target, bool hasTarget)
        {
            if (!float.IsFinite(at.sqrMagnitude) || (pointed != null && Time.time - pointed.StartedAt < settings.cooldown - Slack))
            {
                return;
            }
            NetworkObject spawned = null;
            if (hasTarget && !target.TryGet(out spawned))
            {
                // Gone before the message came in.
                return;
            }
            pointed = new DMPointed(at, spawned);
            DMSounds.Play(settings.sound, at);
        }
    }
}
