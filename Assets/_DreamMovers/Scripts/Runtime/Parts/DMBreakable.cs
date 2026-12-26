using System;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: hard hits crack it, and the last crack breaks it (it disappears for everyone). The server decides; the
    /// number of cracks is synced so every player sees the damage. What else happens (losing value, shards) belongs to
    /// the parts that listen to its events. Needs <see cref="DMImpactSensor"/> on the same object.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMImpactSensor))]
    public class DMBreakable : NetworkBehaviour
    {
        const float CrackCooldownSeconds = 0.25f;

        [SerializeField] DMBreakPreset preset;
        [Tooltip("0이 아니면 프리셋 대신 이 속도(m/s)에서 금이 간다.")]
        [SerializeField, Min(0f)] float crackSpeedOverride;

        readonly NetworkVariable<byte> cracks = new NetworkVariable<byte>();
        /// <summary>Synced: a preset set on the server at spawn does not exist on the players' machines.</summary>
        readonly NetworkVariable<byte> maxCracks = new NetworkVariable<byte>();

        /// <summary>Hits a wrapping still takes instead of a crack.</summary>
        readonly NetworkVariable<byte> padding = new NetworkVariable<byte>();

        /// <summary>Asked for by the dream's tasks: nothing cracks it, or the list could never be finished.</summary>
        readonly NetworkVariable<bool> sturdy = new NetworkVariable<bool>();
        bool startSturdy;

        float lastCrackTime = -10f;
        bool broken;

        /// <summary>Server: it cracked but holds. The share of its value this hit costs.</summary>
        public event Action<float, Vector3> Cracked;
        /// <summary>Server: the last crack, just before it despawns.</summary>
        public event Action Broke;
        /// <summary>Every machine: the number of cracks changed.</summary>
        public event Action CracksChanged;

        public DMBreakPreset Preset => preset != null ? preset : DMBreakPreset.Default;
        public float CrackSpeed => crackSpeedOverride > 0f ? crackSpeedOverride : Preset.crackSpeed;
        public int Cracks => cracks.Value;
        public int Padding => padding.Value;
        public bool IsSturdy => sturdy.Value;
        /// <summary>Server: it takes this many times the usual speed to crack it (lying in a cart). 1 is bare.</summary>
        public float Cushion { get; set; } = 1f;
        public int MaxCracks => maxCracks.Value > 0 ? maxCracks.Value : Preset.maxCracks;
        /// <summary>0 whole, 1 broken.</summary>
        public float Damage => Mathf.Clamp01((float)Cracks / MaxCracks);
        public bool JustCracked => broken || Time.time - lastCrackTime < CrackCooldownSeconds;

        /// <summary>Server, before Spawn: numbers from an antique's data. A null preset keeps the assigned one.</summary>
        public void Configure(DMBreakPreset newPreset, float crackSpeed)
        {
            if (newPreset != null)
            {
                preset = newPreset;
            }
            crackSpeedOverride = crackSpeed;
        }

        /// <summary>Server, before Spawn: nothing will crack this one.</summary>
        public void MakeSturdy() => startSturdy = true;

        public override void OnNetworkSpawn()
        {
            cracks.OnValueChanged += OnCracksValueChanged;
            if (IsServer)
            {
                maxCracks.Value = (byte)Mathf.Clamp(Preset.maxCracks, 1, byte.MaxValue);
                sturdy.Value = startSturdy;
            }
        }

        public override void OnNetworkDespawn() => cracks.OnValueChanged -= OnCracksValueChanged;

        void OnCracksValueChanged(byte previous, byte current) => CracksChanged?.Invoke();

        public bool WouldCrack(float speed) => enabled && !broken && !sturdy.Value && speed >= CrackSpeed * Cushion;

        /// <summary>Server: wrapped up, it takes this many hits before it cracks again.</summary>
        public void ServerPad(int hits) => padding.Value = (byte)Mathf.Clamp(hits, 0, byte.MaxValue);

        /// <summary>Server: a hit that would crack it. True when the wrapping took it.</summary>
        public bool TakeOnPadding()
        {
            if (padding.Value == 0)
            {
                return false;
            }
            padding.Value--;
            // The other contacts of the same hit are covered, too.
            lastCrackTime = Time.time;
            return true;
        }

        /// <summary>Server: one crack from a hit at this speed (m/s), in its middle.</summary>
        public void ServerCrack(float speed) => ServerCrack(speed, transform.position);

        /// <summary>Server: one crack from a hit at this speed (m/s) on this point.</summary>
        public void ServerCrack(float speed, Vector3 point)
        {
            if (!IsServer || !IsSpawned || broken || sturdy.Value)
            {
                return;
            }
            lastCrackTime = Time.time;
            broken = cracks.Value + 1 >= MaxCracks;
            cracks.Value++;
            DMSounds.PlayForEveryone(broken ? Preset.breakSound : Preset.crackSound, transform.position);
            if (!broken)
            {
                // A hit twice as hard as Crack Speed costs twice as much.
                Cracked?.Invoke(Preset.lossPerCrack * (speed / CrackSpeed), point);
                return;
            }
            DMNoise.Report(transform.position, Preset.breakNoiseRadius, gameObject, DMNoiseKind.Break);
            DMRoundEffects.Broke(transform.position);
            Broke?.Invoke();
            NetworkObject.Despawn(true);
        }

        // Shows the enabled checkbox in the inspector.
        void OnEnable() { }
    }
}
