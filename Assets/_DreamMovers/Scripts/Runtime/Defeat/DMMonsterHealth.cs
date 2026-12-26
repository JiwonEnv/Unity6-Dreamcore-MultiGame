using System;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: a monster that can be driven off. It takes blows (<see cref="DMDefeatHit"/>), reels for a moment, and is gone
    /// when its health is. A gone monster stays in the scene, hidden and without a mind, so it can come back if its settings
    /// say so. A monster without this part cannot be hurt. The server decides; everyone sees the synced numbers.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMMonster))]
    public class DMMonsterHealth : NetworkBehaviour
    {
        /// <summary>Server: a monster was driven off.</summary>
        public static event Action<DMMonster> Defeated;

        [SerializeField] DMHealthSettings settings;

        /// <summary>What it has taken so far: 0 is unhurt.</summary>
        readonly NetworkVariable<int> lost = new NetworkVariable<int>();
        readonly NetworkVariable<bool> staggered = new NetworkVariable<bool>();

        DMMonster monster;
        float staggerEnds;
        float nextStagger;
        float returnsAt;
        /// <summary>Where the blow that made it reel came from.</summary>
        Vector3 hitFrom;

        public DMHealthSettings Settings => settings;
        public int Max => settings.health;
        public int Left => Mathf.Max(0, settings.health - lost.Value);
        public bool IsDefeated => Left == 0;
        public bool IsStaggered => staggered.Value;
        /// <summary>It neither moves nor thinks: reeling, or gone.</summary>
        public bool IsHelpless => IsDefeated || IsStaggered;
        /// <summary>When this machine last saw it get hurt (<see cref="Time.time"/>).</summary>
        public float LastHurt { get; private set; } = -100f;

        void Awake() => monster = GetComponent<DMMonster>();

        public override void OnNetworkSpawn()
        {
            lost.OnValueChanged += OnLostChanged;
            ApplyBody();
        }

        public override void OnNetworkDespawn() => lost.OnValueChanged -= OnLostChanged;

        void OnLostChanged(int before, int now)
        {
            if (now > before)
            {
                LastHurt = Time.time;
            }
            ApplyBody();
        }

        /// <summary>Nothing bumps into one that is gone.</summary>
        void ApplyBody() => GetComponent<CapsuleCollider>().enabled = !IsDefeated;

        /// <summary>Server: takes a blow. False when it changed nothing.</summary>
        public bool ServerHit(in DMDefeatHit hit)
        {
            if (!IsSpawned || !IsServer || IsDefeated || hit.Damage <= 0 || !DMMonster.RoundIsOn)
            {
                return false;
            }
            lost.Value = Mathf.Min(settings.health, lost.Value + hit.Damage);
            Debug.Log($"[DreamMovers] {name}: hit for {hit.Damage}, {Left} of {Max} left");
            if (IsDefeated)
            {
                staggered.Value = false;
                returnsAt = Time.time + settings.returnAfterSeconds;
                monster.ServerGoAway();
                Defeated?.Invoke(monster);
                return true;
            }
            monster.ServerShove(hit.Push);
            if (hit.StaggerSeconds > 0f && Time.time >= nextStagger)
            {
                staggerEnds = Time.time + hit.StaggerSeconds;
                nextStagger = staggerEnds + settings.staggerRestSeconds * DMLearning.Amount(DMTrick.Striking, 1f);
                DMLearning.Saw(DMTrick.Striking, transform.position);
                hitFrom = hit.From;
                staggered.Value = true;
            }
            else if (!IsStaggered)
            {
                monster.ServerHurt(hit.From);
            }
            return true;
        }

        void Update()
        {
            if (!IsSpawned || !IsServer)
            {
                return;
            }
            if (staggered.Value && Time.time >= staggerEnds)
            {
                staggered.Value = false;
                monster.ServerHurt(hitFrom);
            }
            if (IsDefeated && settings.returnAfterSeconds > 0f && Time.time >= returnsAt && DMMonster.RoundIsOn)
            {
                nextStagger = 0f;
                lost.Value = 0;
                monster.ServerComeBack();
            }
        }
    }
}
