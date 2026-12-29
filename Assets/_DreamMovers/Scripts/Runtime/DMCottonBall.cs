using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// What is left of a caught doll. Carried like any item (light, unbreakable, worth nothing); dropping it in the
    /// extraction zone revives its player there instead of banking value. The downed player's camera follows it while
    /// they wait (<see cref="DMViewCamera"/>). Ported from the UE5 ADMCottonBall.
    /// </summary>
    public class DMCottonBall : DMValuable
    {
        public static readonly List<DMCottonBall> Balls = new List<DMCottonBall>();

        readonly NetworkVariable<ulong> downedClient = new NetworkVariable<ulong>(ulong.MaxValue);
        /// <summary>The way the doll was facing when it was caught; the waiting camera starts looking that way.</summary>
        readonly NetworkVariable<float> facingYaw = new NetworkVariable<float>();

        readonly NetworkVariable<DMCaughtCause> cause = new NetworkVariable<DMCaughtCause>();

        /// <summary>Set before Spawn, sent with it: a network value cannot be written earlier.</summary>
        ulong startClient = ulong.MaxValue;
        float startYaw;
        DMCaughtCause startCause;

        public override bool IsFriend => true;
        public ulong DownedClient => downedClient.Value;
        public float FacingYaw => facingYaw.Value;
        /// <summary>Who caught this player and what gave them away.</summary>
        public DMCaughtCause Cause => cause.Value;

        public override string DisplayName
        {
            get
            {
                if (downedClient.Value == ulong.MaxValue)
                {
                    return DMText.Of("솜뭉치");
                }
                // The name over its head, so friends know whom they carry.
                return DMGameState.Instance != null && DMGameState.Instance.TryGetPlayer(downedClient.Value, out DMPlayerEntry entry)
                    ? DMText.With($"{entry.Name}의 솜뭉치")
                    : DMText.Of("친구의 솜뭉치");
            }
        }

        protected override void Awake()
        {
            shape = DMShape.Sphere;
            size = Vector3.one * 0.45f;
            massKg = 3f;
            // No breaking or noise parts on its prefab: it never cracks and lands softly.
            tint = new Color(0.96f, 0.94f, 0.9f);
            roughness = 0.95f;
            base.Awake();
        }

        public static DMCottonBall ForClient(ulong clientId)
        {
            foreach (DMCottonBall ball in Balls)
            {
                if (ball.downedClient.Value == clientId)
                {
                    return ball;
                }
            }
            return null;
        }

        /// <summary>Server, before Spawn.</summary>
        public void SetDownedPlayer(ulong clientId, float yaw, DMCaughtCause caughtBy)
        {
            startCause = caughtBy;
            startClient = clientId;
            startYaw = yaw;
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                downedClient.Value = startClient;
                facingYaw.Value = startYaw;
                cause.Value = startCause;
            }
            base.OnNetworkSpawn();
            Balls.Add(this);
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            Balls.Remove(this);
        }

        public override void Extract()
        {
            if (!IsServer || IsExtracted)
            {
                return;
            }
            if (DMGameMode.Instance != null && DMGameMode.Instance.RevivePlayer(downedClient.Value, transform.position + Vector3.up) && LastHolder.HasValue)
            {
                DMDeeds.Add(LastHolder.Value, DMDeed.Revived);
            }
            DMRoundEffects.Delivered(this, false);
            Leave();
        }

        /// <summary>Server: sewn up on the spot. False when its player is not there to come back.</summary>
        public bool ServerReviveAt(Vector3 feet)
        {
            if (!IsServer || IsExtracted || DMGameMode.Instance == null || !DMGameMode.Instance.RevivePlayer(downedClient.Value, feet))
            {
                return false;
            }
            Leave();
            return true;
        }

        void Leave()
        {
            // Not banked: a revived friend is not loot.
            MarkExtracted();
            NetworkObject.Despawn(true);
        }
    }
}
