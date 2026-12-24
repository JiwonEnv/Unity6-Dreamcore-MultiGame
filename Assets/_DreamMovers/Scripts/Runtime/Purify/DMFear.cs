using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: an antique may be frightened. Until it has been calmed (<see cref="DMPurifier"/>) it cannot be delivered or put
    /// into a pocket; broken before that, its fear bursts (<see cref="DMFearBurst"/>). Once calm it is an antique like any
    /// other. The server decides, everyone sees how calm it is.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMValuable))]
    public class DMFear : NetworkBehaviour
    {
        /// <summary>The frightened ones on this machine.</summary>
        public static readonly List<DMFear> Scared = new List<DMFear>();
        /// <summary>Server: it has been calmed.</summary>
        public static event Action<DMFear> Calmed;
        /// <summary>Server: it broke while it was still frightened; it is about to despawn.</summary>
        public static event Action<DMFear> Burst;

        [SerializeField] DMFearSettings settings;

        readonly NetworkVariable<bool> scared = new NetworkVariable<bool>();
        /// <summary>In percent, so it is sent only as often as it shows.</summary>
        readonly NetworkVariable<byte> calm = new NetworkVariable<byte>();

        bool startScared;
        DMBreakable breakable;
        /// <summary>Server: 0..1.</summary>
        float share;
        float soothedAt = -100f;
        int soothedFrame = -1;

        public DMFearSettings Settings => settings;
        public DMValuable Item { get; private set; }
        public bool IsScared => scared.Value;
        /// <summary>0 as frightened as can be, 1 calm.</summary>
        public float Calm => calm.Value * 0.01f;

        void Awake()
        {
            Item = GetComponent<DMValuable>();
            breakable = GetComponent<DMBreakable>();
        }

        /// <summary>Server, before Spawn: this one is frightened.</summary>
        public void MakeScared() => startScared = true;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                scared.Value = startScared;
                if (breakable != null)
                {
                    breakable.Broke += OnBroke;
                }
            }
            scared.OnValueChanged += OnScaredChanged;
            List();
        }

        public override void OnNetworkDespawn()
        {
            scared.OnValueChanged -= OnScaredChanged;
            if (breakable != null)
            {
                breakable.Broke -= OnBroke;
            }
            Scared.Remove(this);
        }

        void OnScaredChanged(bool before, bool now) => List();

        void List()
        {
            Scared.Remove(this);
            if (IsScared)
            {
                Scared.Add(this);
            }
        }

        /// <summary>Server: somebody soothes it, by this much of the whole (0..1). A second one at the same time helps a little less.</summary>
        public void ServerSoothe(float amount)
        {
            if (!IsServer || !IsSpawned || !IsScared || amount <= 0f)
            {
                return;
            }
            share += soothedFrame == Time.frameCount ? amount * settings.helperShare : amount;
            soothedFrame = Time.frameCount;
            soothedAt = Time.time;
            if (share >= 1f)
            {
                share = 1f;
                scared.Value = false;
                Calmed?.Invoke(this);
            }
            Show();
        }

        void Update()
        {
            if (!IsSpawned || !IsServer || !IsScared || share <= 0f || Time.time - soothedAt < settings.holdSeconds)
            {
                return;
            }
            share = Mathf.Max(0f, share - settings.slipPerSecond * Time.deltaTime);
            Show();
        }

        void Show() => calm.Value = (byte)Mathf.FloorToInt(share * 100f + 0.001f);

        void OnBroke()
        {
            if (!IsScared)
            {
                return;
            }
            DMFearBurst.Spread(settings, transform.position, transform);
            Burst?.Invoke(this);
        }
    }
}
