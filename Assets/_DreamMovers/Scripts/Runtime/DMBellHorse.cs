using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Bell Horse: blind, hunts by sound. It stands at its post until a noise reaches it (a bumped antique, sprinting,
    /// the butler's bell, wardrobe doors), then charges to where the sound came from, faster than a sprinting doll.
    /// There it listens for a few seconds, tries a spot or two around it (<see cref="DMSpotSearch"/>) and walks back. A doll that keeps still is safe even right beside it.
    /// Its own bells jingle while it runs, which is the players' warning (shown on the HUD until there is audio).
    /// Its ears are a <see cref="DMHearingSense"/> with the hearing asset of its profile. Faint sounds (landings, light
    /// bumps) only turn its head; more of them from the same place, the nearer the sooner, or any loud one (sprinting, wardrobe doors, hard bumps,
    /// breaking, the butler's bell through any wall), sends it. Before charging it rears up for a moment with its bells
    /// clanging, which is the warning to get out of the way; at the end of the run it is winded for a moment, and then it
    /// catches nobody (<see cref="DMChargeAbility"/>).
    /// Ported from the UE5 ADMBellHorse (meters, m/s).
    /// </summary>
    public class DMBellHorse : DMMonster
    {
        DMBellHorseProfile Own => (DMBellHorseProfile)Profile;

        DMBellHorseBody body;
        Vector3 post;
        /// <summary>Where the sound it minds came from; synced, everyone sees which way it listens.</summary>
        readonly NetworkVariable<Vector3> noiseAt = new NetworkVariable<Vector3>();
        /// <summary>A loud sound it could not run to yet (it is winded).</summary>
        Vector3? calledTo;
        /// <summary>Something faint it heard while searching and has not gone to look at yet (it is winded).</summary>
        Vector3? wondersAt;
        /// <summary>Until then it only turns its head to a decoy: it knows the trick.</summary>
        float doubtsDecoysUntil;
        /// <summary>When it last heard something faint; it listens on from then.</summary>
        float faintAt;
        /// <summary>The sound it is minding, for telling whoever it catches.</summary>
        DMNoiseKind noiseKind;
        readonly DMSpotSearch search = new DMSpotSearch();
        /// <summary>Where it began to run, so it looks on the way the sound was going away from it.</summary>
        Vector3 ranFrom;
        /// <summary>Null for one that cannot charge: it only turns its head.</summary>
        DMChargeAbility charge;

        public override string DisplayName => DMText.Key("종 달린 말");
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
            body = new DMBellHorseBody(this, Own);
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (IsServer)
            {
                post = transform.position;
            }
        }

        /// <summary>The neck moves on every machine.</summary>
        void LateUpdate()
        {
            if (IsSpawned)
            {
                bool listening = State == DMMonsterState.Alert || State == DMMonsterState.Charge;
                body.Move(this, listening ? noiseAt.Value : (Vector3?)null, State == DMMonsterState.Search, IsWinded, Time.deltaTime);
            }
        }

        /// <summary>How far its neck is turned from its body (degrees, left is negative).</summary>
        public float NeckYaw => Mathf.DeltaAngle(0f, body.Neck.localEulerAngles.y);

        protected override void OnHeard(DMHeardNoise noise)
        {
            if (!noise.Loud || (noise.Kind == DMNoiseKind.Decoy && Time.time < doubtsDecoysUntil))
            {
                if (State == DMMonsterState.Idle || State == DMMonsterState.Return || State == DMMonsterState.Alert)
                {
                    noiseAt.Value = noise.Position;
                    noiseKind = noise.Kind;
                    faintAt = Time.time;
                    StopMoving();
                    SetState(DMMonsterState.Alert);
                }
                else if (State == DMMonsterState.Search && Own.search != null)
                {
                    // It is looking for someone right here: even a faint sound is worth a look.
                    noiseKind = noise.Kind;
                    wondersAt = ReachablePoint(noise.Position);
                }
                return;
            }
            // Sounds come from wherever things hit (next to a wall, under furniture): head for the nearest walkable spot,
            // or the move fails and the horse never comes.
            noiseKind = noise.Kind;
            if (noise.Kind == DMNoiseKind.Decoy)
            {
                doubtsDecoysUntil = Time.time + DMLearning.Amount(DMTrick.Decoy, 0f);
                DMLearning.Saw(DMTrick.Decoy, noise.Position);
            }
            Disturb(noise.Position);
        }

        /// <summary>A blow tells it where someone is as well as any loud sound.</summary>
        protected override void OnHurt(Vector3 from)
        {
            noiseKind = DMNoiseKind.Other;
            Disturb(from);
        }

        /// <summary>On its way home it minds no sound any more: whoever is in the way was just too close.</summary>
        protected internal override DMCaughtWhy WhyCaught(DMDoll doll) =>
            State == DMMonsterState.Return ? DMCaughtWhy.TooClose : DMCaughtWords.Heard(noiseKind);

        /// <summary>Runs there, or turns the run it is on; winded, as soon as it has its breath back.</summary>
        void Disturb(Vector3 at)
        {
            Vector3 goal = ReachablePoint(at);
            noiseAt.Value = goal;
            calledTo = null;
            wondersAt = null;
            if (charge == null || charge.Redirect(goal))
            {
                return;
            }
            if (charge.TryCharge(goal))
            {
                ranFrom = transform.position;
                SetState(DMMonsterState.Charge);
            }
            else
            {
                calledTo = goal;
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
            wondersAt = null;
            hearing.Forget();
            SetState(DMMonsterState.Idle);
        }

        /// <summary>Listens at one spot after the other, then goes home.</summary>
        void LookAround()
        {
            if (wondersAt.HasValue && !IsWinded)
            {
                Vector3 there = wondersAt.Value;
                wondersAt = null;
                search.Plan(Own.search, there, there, (there - transform.position).normalized, AreaMask);
                MoveTo(there, Own.searchSpeed);
                return;
            }
            DMSearchStep step = Own.search != null ? search.Step(IsMoveDone(), Time.time, StateAge)
                : StateAge > Own.searchSeconds ? DMSearchStep.InVain : DMSearchStep.Stay;
            if (step == DMSearchStep.Next)
            {
                MoveTo(search.Spot, Own.searchSpeed);
            }
            else if (step != DMSearchStep.Stay)
            {
                SetState(DMMonsterState.Return);
                MoveTo(post, Own.returnSpeed);
            }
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
                    TurnToward(noiseAt.Value, Own.turnSpeed, deltaTime);
                    if (Time.time - faintAt > Own.alertSeconds)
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
                        if (Own.search != null)
                        {
                            Vector3 here = transform.position;
                            search.Plan(Own.search, here, ReachablePoint(here), (here - ranFrom).normalized, AreaMask);
                        }
                    }
                    break;

                case DMMonsterState.Search:
                    // Where the sound was, and around it; anyone who bumps into it now is caught.
                    Watch();
                    LookAround();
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
