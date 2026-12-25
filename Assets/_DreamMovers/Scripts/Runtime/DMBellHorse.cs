using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Bell Horse: blind, hunts by sound. It stands at its post until a noise reaches it (a bumped antique, sprinting,
    /// the butler's bell, wardrobe doors), then charges to where the sound came from, faster than a sprinting doll.
    /// There it searches for a few seconds and walks back. A doll that keeps still is safe even right beside it.
    /// Its own bells jingle while it runs, which is the players' warning (shown on the HUD until there is audio).
    /// Its ears are a <see cref="DMHearingSense"/> with the hearing asset of its profile. Faint sounds (landings, light
    /// bumps) only turn its head; a second one soon after, or any loud one (sprinting, wardrobe doors, hard bumps,
    /// breaking, the butler's bell through any wall), sends it. Before charging it rears up for a moment with its bells
    /// clanging, which is the warning to get out of the way; at the end of the run it is winded for a moment, and then it
    /// catches nobody (<see cref="DMChargeAbility"/>).
    /// Ported from the UE5 ADMBellHorse (meters, m/s).
    /// </summary>
    public class DMBellHorse : DMMonster
    {
        static readonly Color Patina = new Color(0.22f, 0.42f, 0.36f);
        static readonly Color Bronze = new Color(0.45f, 0.3f, 0.16f);
        static readonly Color BellBrass = new Color(0.85f, 0.62f, 0.26f);

        DMBellHorseProfile Own => (DMBellHorseProfile)Profile;

        Vector3 post;
        Vector3 noiseLocation;
        /// <summary>A loud sound it could not run to yet (it is winded).</summary>
        Vector3? calledTo;
        /// <summary>Null for one that cannot charge: it only turns its head.</summary>
        DMChargeAbility charge;

        public override string DisplayName => "종 달린 말";
        public override float Radius => 0.5f;
        public override float Height => 1.6f;
        public override float HalfLength => 0.9f;
        public Vector3 Post => post;

        protected override void Awake()
        {
            base.Awake();
            charge = GetComponent<DMChargeAbility>();
        }

        protected override void BuildBody()
        {
            // Facing +Z. Thin legs, a long body hung with bells, drooping neck, eyeless head.
            AddPart("Body", DMShape.Cube, new Vector3(0f, 0f, 30f), new Vector3(1.7f, 0.55f, 0.55f), Patina, 0.45f, 1f);
            AddPart("Neck", DMShape.Cylinder, new Vector3(95f, 0f, 30f), new Vector3(0.25f, 0.25f, 0.8f), Patina, 0.45f, 1f, new Vector3(-50f, 0f, 0f));
            AddPart("Head", DMShape.Cube, new Vector3(130f, 0f, -5f), new Vector3(0.5f, 0.25f, 0.3f), Bronze, 0.4f, 1f, new Vector3(-35f, 0f, 0f));
            for (int i = 0; i < 4; ++i)
            {
                Vector3 at = new Vector3(i < 2 ? 65f : -65f, i % 2 == 1 ? 20f : -20f, -35f);
                AddPart($"Leg{i}", DMShape.Cylinder, at, new Vector3(0.07f, 0.07f, 0.9f), Bronze, 0.5f, 1f);
            }
            // Bells of different sizes along the belly and back: polished, so they glint.
            float[] bellX = { -70f, -35f, 0f, 35f, 70f, -50f, 20f, 55f };
            for (int i = 0; i < bellX.Length; ++i)
            {
                bool belly = i < 5;
                float bellSize = 0.16f + 0.05f * (i % 3);
                AddPart($"Bell{i}", DMShape.Cone, new Vector3(bellX[i], belly ? 0f : (i % 2 == 1 ? 30f : -30f), belly ? -8f : 50f),
                    Vector3.one * bellSize, BellBrass, 0.2f, 1f);
            }
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (IsServer)
            {
                post = transform.position;
            }
        }

        protected override void OnHeard(DMHeardNoise noise)
        {
            if (!noise.Loud)
            {
                if (State == DMMonsterState.Idle || State == DMMonsterState.Return || State == DMMonsterState.Alert)
                {
                    noiseLocation = noise.Position;
                    StopMoving();
                    SetState(DMMonsterState.Alert);
                }
                return;
            }
            // Sounds come from wherever things hit (next to a wall, under furniture): head for the nearest walkable spot,
            // or the move fails and the horse never comes.
            Disturb(noise.Position);
        }

        /// <summary>A blow tells it where someone is as well as any loud sound.</summary>
        protected override void OnHurt(Vector3 from) => Disturb(from);

        /// <summary>Runs there, or turns the run it is on; winded, as soon as it has its breath back.</summary>
        void Disturb(Vector3 at)
        {
            noiseLocation = ReachablePoint(at);
            calledTo = null;
            if (charge == null || charge.Redirect(noiseLocation))
            {
                return;
            }
            if (charge.TryCharge(noiseLocation))
            {
                SetState(DMMonsterState.Charge);
            }
            else
            {
                calledTo = noiseLocation;
            }
        }

        bool IsWinded => charge != null && charge.Phase == DMAbilityPhase.Recovery;

        /// <summary>Whoever comes too close is caught, unless it is out of breath.</summary>
        void Watch()
        {
            if (Catch != null && !IsWinded)
            {
                Catch.Watch();
            }
        }

        /// <summary>Charging but still rearing up (the warning before it runs).</summary>
        public bool IsRearing => charge != null && charge.Phase == DMAbilityPhase.Windup;

        /// <summary>Tests: send it home and stop it, so a noisy check does not leave it in the way.</summary>
        public void ServerPark()
        {
            ServerPlace(post, transform.eulerAngles.y);
            StopMoving();
            calledTo = null;
            hearing.Forget();
            SetState(DMMonsterState.Idle);
        }

        protected override void ServerThink(float deltaTime)
        {
            if (calledTo.HasValue && !IsWinded)
            {
                Disturb(calledTo.Value);
            }
            switch (State)
            {
                case DMMonsterState.Alert:
                    // Head turned toward the faint sound, listening; nothing more: back to its post.
                    Watch();
                    TurnToward(noiseLocation, Own.turnSpeed, deltaTime);
                    if (StateAge > Own.alertSeconds)
                    {
                        SetState(DMMonsterState.Return);
                        MoveTo(post, Own.returnSpeed);
                    }
                    break;

                case DMMonsterState.Charge:
                    Watch();
                    // Over, or stopped by a blow: it looks around there.
                    if (IsWinded || !charge.IsBusy)
                    {
                        SetState(DMMonsterState.Search);
                    }
                    break;

                case DMMonsterState.Search:
                    // Standing where the sound was; anyone who bumps into it now is caught.
                    Watch();
                    if (!IsWinded)
                    {
                        transform.Rotate(0f, 60f * deltaTime, 0f, Space.World);
                    }
                    if (StateAge > Own.searchSeconds)
                    {
                        SetState(DMMonsterState.Return);
                        MoveTo(post, Own.returnSpeed);
                    }
                    break;

                case DMMonsterState.Return:
                    Watch();
                    if (IsMoveDone())
                    {
                        SetState(DMMonsterState.Idle);
                    }
                    break;
            }
        }
    }
}
