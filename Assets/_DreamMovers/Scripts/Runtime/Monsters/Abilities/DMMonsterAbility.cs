using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: one thing a monster can do, always in the same order: it warns (windup), it happens (active), it leaves the
    /// monster open (recovery), then it needs a while (cooldown). Give a prefab the parts it should have; its brain
    /// (<see cref="DMMonster"/>) only says when. A blow that makes the monster reel stops it, so a warning can be
    /// answered. The server runs it; everyone sees the phase, hears its sounds and can draw it.
    /// A new one: inherit this and <see cref="DMAbilitySettings"/>, and fill in <see cref="Execute"/>.
    /// </summary>
    [RequireComponent(typeof(DMMonster))]
    public abstract class DMMonsterAbility : NetworkBehaviour
    {
        [Tooltip("이 능력의 숫자.")]
        [SerializeField] DMAbilitySettings settings;

        readonly NetworkVariable<DMAbilityPhase> phase = new NetworkVariable<DMAbilityPhase>();

        float phaseStartedAt;
        /// <summary>Server: rested again at this time (<see cref="Time.time"/>).</summary>
        float readyAt;
        /// <summary>Server: a blow stopped it; not before this, however good the reason.</summary>
        float stoppedUntil;

        protected DMMonster Monster { get; private set; }
        public DMAbilitySettings Settings => settings;
        public DMAbilityPhase Phase => phase.Value;
        public bool IsBusy => Phase != DMAbilityPhase.Ready;
        /// <summary>How long it has been in this phase, on this machine.</summary>
        public float PhaseAge => Time.time - phaseStartedAt;
        /// <summary>It keeps the monster on the spot right now.</summary>
        public virtual bool Plants => (Phase == DMAbilityPhase.Windup && settings.standsInWindup) || (Phase == DMAbilityPhase.Recovery && settings.standsInRecovery);

        protected virtual void Awake() => Monster = GetComponent<DMMonster>();

        public override void OnNetworkSpawn() => phase.OnValueChanged += OnPhaseChanged;

        public override void OnNetworkDespawn() => phase.OnValueChanged -= OnPhaseChanged;

        /// <summary>Every machine.</summary>
        void OnPhaseChanged(DMAbilityPhase before, DMAbilityPhase now)
        {
            phaseStartedAt = Time.time;
            DMSoundCue cue = now == DMAbilityPhase.Windup ? settings.windupCue
                : now == DMAbilityPhase.Active ? settings.activeCue
                : now == DMAbilityPhase.Recovery ? settings.recoveryCue : DMSoundCue.None;
            if (cue != DMSoundCue.None)
            {
                DMSounds.Play(cue, transform.position + Vector3.up);
            }
        }

        /// <summary>Server: starts it if it is ready. False: still busy or resting.</summary>
        /// <param name="rested">Do not wait for the cooldown.</param>
        protected bool Begin(bool rested = false)
        {
            if (IsBusy || Time.time < stoppedUntil || (!rested && Time.time < readyAt))
            {
                return false;
            }
            phase.Value = DMAbilityPhase.Windup;
            return true;
        }

        /// <summary>Server: called off, without a recovery.</summary>
        internal void Cancel()
        {
            if (IsBusy)
            {
                phase.Value = DMAbilityPhase.Ready;
                Ended();
            }
        }

        /// <summary>Server: a blow stops it. It has to rest as if it had been used.</summary>
        internal void Stop()
        {
            if (IsBusy)
            {
                stoppedUntil = Time.time + settings.cooldownSeconds;
                Cancel();
            }
        }

        /// <summary>Server, every frame while the monster has its wits; after the brain.</summary>
        internal void Think(float deltaTime)
        {
            if (Phase == DMAbilityPhase.Windup)
            {
                if (!WindUp(deltaTime))
                {
                    Cancel();
                }
                else if (PhaseAge >= settings.windupSeconds)
                {
                    readyAt = Time.time + settings.cooldownSeconds;
                    phase.Value = DMAbilityPhase.Active;
                    Execute();
                }
            }
            else if (Phase == DMAbilityPhase.Active)
            {
                if (IsDone() && PhaseAge >= settings.activeSeconds)
                {
                    phase.Value = DMAbilityPhase.Recovery;
                }
            }
            else if (Phase == DMAbilityPhase.Recovery && PhaseAge >= settings.recoverySeconds)
            {
                phase.Value = DMAbilityPhase.Ready;
                Ended();
            }
        }

        /// <summary>How the body moves with it, now, on this machine.</summary>
        public DMAbilityPose Pose => !IsSpawned ? default
            : Phase == DMAbilityPhase.Windup ? settings.windupPose
            : Phase == DMAbilityPhase.Active ? settings.activePose
            : Phase == DMAbilityPhase.Recovery ? settings.recoveryPose : default;

        /// <summary>Server, each frame of the warning. False calls it off.</summary>
        protected virtual bool WindUp(float deltaTime) => true;

        /// <summary>Server: the warning is over, now it happens.</summary>
        protected abstract void Execute();

        /// <summary>Server, each frame while it happens: true once it has done what it does.</summary>
        protected virtual bool IsDone() => true;

        /// <summary>Server: over or called off.</summary>
        protected virtual void Ended() { }
    }
}
