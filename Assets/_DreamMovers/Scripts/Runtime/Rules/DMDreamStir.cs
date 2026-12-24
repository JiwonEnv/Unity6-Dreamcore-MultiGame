using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The dream stirs in its sleep (GDD 4.4): once each time stability falls below a threshold, the screen shakes and
    /// things roll. The room itself never turns (that would drag the navmesh, colliders and every synced position with
    /// it): the server tilts gravity a little for a few seconds, and each player's camera leans along.
    /// Turned off as a whole in its settings (<see cref="DMStirSettings.stirs"/>); then nothing ever tilts.
    /// Without a time limit stability never falls, so the dream does not stir by itself.
    /// Dolls keep their feet: they are moved by their owners and only use the downward part of gravity.
    /// On the game state's object, so it exists for the whole room.
    /// </summary>
    public class DMDreamStir : NetworkBehaviour
    {
        public static DMDreamStir Instance { get; private set; }

        [SerializeField] DMStirSettings settings;

        int nextThreshold;
        float startedAt = -1000f;
        float heading;
        bool tilting;
        Vector3 levelGravity;

        public DMStirSettings Settings => settings;
        /// <summary>The dream does this at all.</summary>
        public bool IsOn => settings != null && settings.stirs;
        /// <summary>Colors follow the dream's stability while it is played.</summary>
        public bool FadesColor => settings != null && settings.fadesColor;
        public bool IsStirring => IsOn && Time.time - startedAt < settings.seconds;
        /// <summary>How many times it has stirred this round (server).</summary>
        public int StirCount { get; private set; }

        /// <summary>0 at both ends, 1 in the middle of a stir.</summary>
        float Strength => IsStirring ? Mathf.Sin((Time.time - startedAt) / settings.seconds * Mathf.PI) : 0f;

        /// <summary>Flat, the way things roll right now.</summary>
        Vector3 Downhill => Quaternion.Euler(0f, heading + (Time.time - startedAt) / settings.seconds * settings.sweepDegrees, 0f) * Vector3.forward;

        /// <summary>The lean of the room for this player's camera, in world space; level when the player turned the lean off (things still roll).</summary>
        public Quaternion CameraTilt
        {
            get
            {
                if (!IsStirring || DMSettings.Current.reduceShake)
                {
                    return Quaternion.identity;
                }
                float degrees = settings.tiltDegrees * settings.cameraTiltShare * Strength;
                return Quaternion.AngleAxis(-degrees, Vector3.Cross(Vector3.up, Downhill));
            }
        }

        public override void OnNetworkSpawn() => Instance = this;

        public override void OnNetworkDespawn()
        {
            LevelGravity();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Update()
        {
            if (!IsSpawned || !IsServer || !IsOn)
            {
                return;
            }
            DMGameState state = DMGameState.Instance;
            if (state == null || state.RoundState != DMRoundState.Playing)
            {
                nextThreshold = 0;
                StirCount = 0;
                return;
            }
            // Several thresholds passed at once (a big delivery) make one stir, not two on top of each other.
            bool passed = false;
            while (nextThreshold < settings.thresholds.Count && state.Stability <= settings.thresholds[nextThreshold])
            {
                ++nextThreshold;
                passed = true;
            }
            if (passed)
            {
                ServerStir();
            }
        }

        /// <summary>Server: stir now. Nothing happens when stirring is off.</summary>
        public void ServerStir()
        {
            if (!IsOn)
            {
                return;
            }
            ++StirCount;
            Debug.Log($"[DreamMovers] the dream stirs ({StirCount})");
            StirRpc(Random.Range(0f, 360f));
        }

        [Rpc(SendTo.ClientsAndHost)]
        void StirRpc(float direction)
        {
            startedAt = Time.time;
            heading = direction;
            if (settings != null && DMViewCamera.Instance != null)
            {
                DMViewCamera.Instance.Shake.Add(settings.trauma, settings.shake);
            }
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer)
            {
                return;
            }
            DMGameState state = DMGameState.Instance;
            if (!IsStirring || state == null || state.RoundState != DMRoundState.Playing)
            {
                LevelGravity();
                return;
            }
            if (!tilting)
            {
                levelGravity = Physics.gravity;
                tilting = true;
            }
            Vector3 downhill = Downhill;
            float strength = Strength;
            Physics.gravity = Quaternion.AngleAxis(-settings.tiltDegrees * strength, Vector3.Cross(Vector3.up, downhill)) * levelGravity;
            for (int i = DMStirReaction.All.Count - 1; i >= 0; --i)
            {
                DMStirReaction.All[i].ServerStir(downhill * strength);
            }
        }

        void LevelGravity()
        {
            if (tilting)
            {
                Physics.gravity = levelGravity;
                tilting = false;
            }
        }
    }
}
