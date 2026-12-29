using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Candlestick Butler: walks a patrol loop, looking around as it goes; its candle is a real spotlight that turns with
    /// its head. It sees wide up close and narrow far away, and notices slower the farther off, the darker, the more hidden
    /// and the stiller a doll is (<see cref="DMSightSense"/>, <see cref="DMDollExposure"/>). Behind its back is safe.
    /// It does not go from calm to chase in one step: half noticing something it stops and stares, then walks over to check
    /// (Suspicious); nearly sure, or bothered twice by the same place, it looks through the place and is quicker to notice
    /// (Wary); only a full meter is a chase, with its hand bell, which the bell horse hears from far away. It follows slower
    /// than a walking doll. Hiding behind furniture or a carried antique breaks line of sight.
    /// Things lying where they did not lie before bother it, too (<see cref="DMTraceMemory"/>).
    /// After losing a doll it searches the spots around where it last saw it, the way it was heading first. A doll it
    /// watched climb into a wardrobe is not safe there: it walks up, waits, and opens the doors. A small director in
    /// it keeps the pressure even (as the director in Alien: Isolation does): after a long chase it patrols away from
    /// the players for a while and notices more slowly; after a long quiet spell it heads their way.
    /// Its head turns first and its body follows, both with a top speed and a soft start and stop.
    /// Ported from the UE5 ADMButler (meters, m/s).
    /// </summary>
    public class DMButler : DMMonster
    {
        [Tooltip("World patrol loop; set by the game mode on generated maps.")]
        [SerializeField] List<Vector3> patrolPoints = new List<Vector3>();

        readonly NetworkVariable<byte> suspicion = new NetworkVariable<byte>();
        /// <summary>Whom <see cref="suspicion"/> is about.</summary>
        readonly NetworkVariable<ulong> noticing = new NetworkVariable<ulong>(ulong.MaxValue);
        /// <summary>Head (and candle) yaw against the body, degrees; the server turns it, everyone shows it.</summary>
        readonly NetworkVariable<float> lookYaw = new NetworkVariable<float>();

        internal DMButlerProfile Own => (DMButlerProfile)Profile;

        int patrolIndex;
        float pauseUntil;
        DMDoll target;
        float targetSince;
        /// <summary>Where the search it is on began.</summary>
        Vector3 lostAt;
        /// <summary>When it next looks in where it keeps losing them.</summary>
        float nextVisit;
        /// <summary>When it last chose its way again while following someone.</summary>
        internal float LastRepathTime { get; set; }
        /// <summary>When the butler started standing still in a chase without being able to catch (0 = moving or catching).</summary>
        float chaseStallSince;
        /// <summary>What gave away the doll it is after.</summary>
        DMCaughtWhy spottedFor;
        /// <summary>Null for one without a bell.</summary>
        DMBellAbility bell;
        /// <summary>Null for one that does not speak with their voices.</summary>
        DMMimicAbility mimic;
        DMButlerBody body;
        DMButlerSpots spots;
        DMButlerSuspicion doubt;
        DMButlerWardrobe wardrobe;
        /// <summary>Null for one that does not care where things lie.</summary>
        DMTraceMemory traces;
        /// <summary>Keeps the pressure on the players even.</summary>
        DMButlerDirector director;
        float lastTraceTime;
        bool trace;

        /// <summary>Server: turns the head and the body.</summary>
        internal DMButlerGaze Gaze { get; private set; }
        /// <summary>Clients: the synced yaw, smoothed between updates.</summary>
        float shownYaw;
        float shownVelocity;
        /// <summary>The speed it was told to walk at; it slows down while its body still faces elsewhere.</summary>
        float walkSpeed;

        public override string DisplayName => DMText.Key("촛대 집사");
        // About 190 cm: a head taller than the dolls' whole body.
        public override float Radius => 0.3f;
        public override float Height => 1.9f;
        public override bool ShowsItsMind => true;
        /// <summary>0..1, how close it is to spotting someone. Drives the "?" over its head.</summary>
        public override float Suspicion => suspicion.Value / 255f;
        public override float NoticeOf(ulong clientId) => noticing.Value == clientId ? Suspicion : 0f;
        public Light Candlelight => body.Candlelight;
        /// <summary>Director pressure, 0..1 (tests and traces).</summary>
        public float Menace => director.Menace;
        /// <summary>On a breather after a hard chase: patrolling away and noticing slower.</summary>
        public bool OnBreather => director.OnBreather;
        public override bool IsResting => director != null && director.OnBreather;
        /// <summary>How many spots the current search covers (tests).</summary>
        public int SearchSpotCount => spots.Count;
        /// <summary>Going to (or standing at) a wardrobe it saw someone climb into.</summary>
        public bool IsInspecting => wardrobe.Spot != null;
        /// <summary>The doll it is after, or thinks it saw; null when calm (tests).</summary>
        public DMDoll Attention => State == DMMonsterState.Chase ? target : doubt.Suspect;
        /// <summary>Head yaw against the body, degrees (left is negative).</summary>
        public float LookYaw => IsServer ? Gaze.HeadYaw : lookYaw.Value;
        /// <summary>Flat direction its head faces.</summary>
        public override Vector3 LookDirection => Quaternion.Euler(0f, transform.eulerAngles.y + LookYaw, 0f) * Vector3.forward;

        protected override void Awake()
        {
            Gaze = new DMButlerGaze(Own);
            director = new DMButlerDirector(Own);
            spots = new DMButlerSpots(this);
            doubt = new DMButlerSuspicion(this, spots);
            wardrobe = new DMButlerWardrobe(this);
            traces = Own.traces != null ? new DMTraceMemory(Own.traces) : null;
            base.Awake();
            bell = GetComponent<DMBellAbility>();
            mimic = GetComponent<DMMimicAbility>();
            sight.Eye = body.Eyes;
            // It turns its body itself, after its head.
            agent.updateRotation = false;
            trace = DMArgs.Has("dmbutlertrace");
        }

        /// <summary>Before Spawn (server): the patrol loop in world space.</summary>
        public void SetPatrolPoints(List<Vector3> worldPoints) => patrolPoints = new List<Vector3>(worldPoints);

        protected override void BuildBody()
        {
            body = new DMButlerBody(this, Own);
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (IsServer)
            {
                if (patrolPoints.Count == 0)
                {
                    patrolPoints.Add(transform.position);
                }
                ResumePatrol();
            }
        }

        /// <summary>The head (and the candle and eyes on it) turns on every machine.</summary>
        void LateUpdate()
        {
            if (!IsSpawned || body == null)
            {
                return;
            }
            body.Move(Catch, bell, State == DMMonsterState.Chase ? 0f : Suspicion, Time.deltaTime);
            if (!IsServer)
            {
                shownYaw = Mathf.SmoothDampAngle(shownYaw, lookYaw.Value, ref shownVelocity, 0.06f);
                body.Head.localRotation = Quaternion.Euler(0f, shownYaw, 0f);
            }
        }

        protected override void OnServerPlaced()
        {
            // Placed by a test: look straight ahead and start the glances over.
            Gaze.LookAhead();
            ShowHead();
        }

        /// <summary>Turns the head on this machine and tells the others.</summary>
        void ShowHead()
        {
            float yaw = Gaze.HeadYaw;
            body.Head.localRotation = Quaternion.Euler(0f, yaw, 0f);
            // Small steps are not worth a message; the last one to come to rest is.
            if (Mathf.Abs(lookYaw.Value - yaw) > 1f || (Gaze.HeadResting && !Mathf.Approximately(lookYaw.Value, yaw)))
            {
                lookYaw.Value = yaw;
            }
        }

        void Turn(float deltaTime)
        {
            if (IsReaching || deltaTime <= 0f)
            {
                // Reaching turns the whole body to the doll.
                Gaze.Hold();
                return;
            }
            Vector3 going = agent.desiredVelocity;
            going.y = 0f;
            bool walking = agent.hasPath && going.sqrMagnitude > 0.01f;
            float pace = Gaze.Turn(transform, walking ? going : (Vector3?)null, State == DMMonsterState.Chase ? Own.chaseTurnBoost : 1f, deltaTime);
            ShowHead();
            agent.speed = walkSpeed * pace * DMStrength.Speed;
        }

        /// <summary>Walk there; see <see cref="DMButlerGaze"/> for the turning.</summary>
        internal void Go(Vector3 goal, float speed, bool rightUpTo = false)
        {
            Gaze.StopSweeping();
            walkSpeed = speed;
            MoveTo(goal, speed, rightUpTo);
        }

        protected override void OnMonsterStateChanged() => body.Show(State);

        /// <summary>Would notice the doll, however slowly: in its view and not too hidden.</summary>
        public bool CanSee(DMDoll doll) => SightRateOf(doll) > 0f;

        public bool CanSee(DMDoll doll, out float distance, out string why)
        {
            DMSightSense.Glimpse glimpse = sight.LookAt(doll, LookDirection, true, out why);
            distance = glimpse.Distance;
            return glimpse.Rate > 0f;
        }

        /// <summary>How fast it would notice the doll from where it is and how much of it shows; what the doll does and the light are not in it (tests).</summary>
        public float SightRateOf(DMDoll doll) => sight.LookAt(doll, LookDirection).Rate;

        /// <summary>How quickly it notices now: half as fast on a breather, quicker once uneasy.</summary>
        float Alertness => (OnBreather ? 0.5f : 1f)
            * (State == DMMonsterState.Wary || State == DMMonsterState.Search ? Profile.awareness.alertSensitivity : 1f);

        /// <summary>It stopped and stares at what it half saw: the moment to get out of its sight.</summary>
        bool IsStaring => State == DMMonsterState.Suspicious && StateAge < Own.stareSeconds;

        void CallOthers(bool rested)
        {
            if (bell != null)
            {
                bell.TryRing(rested);
            }
        }

        void Watch()
        {
            if (Catch != null)
            {
                Catch.Watch();
            }
        }

        bool Reaches(DMDoll doll) => Catch != null && Catch.CanCatch(doll);

        protected internal override DMCaughtWhy WhyCaught(DMDoll doll) =>
            State == DMMonsterState.Chase && doll == target ? spottedFor : DMCaughtWhy.TooClose;

        protected internal override void OnCaught() => ResumePatrol();

        /// <summary>
        /// Walk to the last known spot (or the nearest walkable point to it) and look around; then, unless the doll was
        /// out of reach rather than lost, a spot ahead of it the way it was going and one to the side.
        /// </summary>
        /// <param name="unseenFor">How long ago it saw the doll there (s).</param>
        void BeginSearch(Vector3 lastKnown, Vector3 heading, bool unreachable, float unseenFor = 0f)
        {
            if (unreachable)
            {
                Perception.GiveUpOn(lastKnown);
            }
            Debug.Log($"[DreamMovers] {name}: {(unreachable ? "cannot reach the doll" : "lost sight of the doll")}, searching around {lastKnown}, it was heading {heading}");
            chaseStallSince = 0f;
            wardrobe.Stop();
            SetState(DMMonsterState.Search);
            Perception.Calm();
            // The last place it saw the doll, not where the doll is now.
            lostAt = lastKnown;
            spots.Begin(lastKnown, unreachable ? Vector3.zero : DirectionOf(heading), unseenFor, Own.chaseSpeed);
        }

        /// <summary>Looked through every spot and found nobody. One that knows about wardrobes looks into one, too.</summary>
        internal void SearchedInVain()
        {
            if (State == DMMonsterState.Wary)
            {
                doubt.NoteSneaking();
            }
            else if (DMLearning.Level(DMTrick.Hiding) > 0 && wardrobe.TryGuess(lostAt, DMLearning.Amount(DMTrick.Hiding, 0f)))
            {
                return;
            }
            ResumePatrol();
        }

        /// <summary>Between two points of its loop it now and then looks in where it keeps losing them.</summary>
        bool VisitsWhereItLost(float now)
        {
            if (now < nextVisit || !DMLearning.TryGetFavorite(DMTrick.Losing, out Vector3 place))
            {
                return false;
            }
            nextVisit = now + DMLearning.Amount(DMTrick.Losing, 0f);
            Go(ReachablePoint(place), Own.patrolSpeed);
            return true;
        }

        /// <summary>Standing still tells no direction: then on past the spot, the way it is looking.</summary>
        internal Vector3 DirectionOf(Vector3 heading) => heading.magnitude < 0.3f ? LookDirection : heading;

        /// <param name="why">What gave it away, when that is not how it looked just now.</param>
        internal void BeginChase(DMDoll doll, DMCaughtWhy why = DMCaughtWhy.Unknown)
        {
            target = doll;
            targetSince = Time.time;
            spottedFor = why != DMCaughtWhy.Unknown ? why : doll.TryGetComponent(out DMDollExposure exposure) ? exposure.WhySeen : DMCaughtWhy.Seen;
            Perception.Found(doll);
            wardrobe.Stop();
            doubt.Forget();
            SetState(DMMonsterState.Chase);
            chaseStallSince = 0f;
            // Someone new: it calls at once, however lately it rang.
            CallOthers(true);
            Go(ReachablePoint(doll.transform.position), Own.chaseSpeed, true);
        }

        /// <summary>
        /// Nobody can lead it around while the others work under its nose: after a moment with one doll it turns to another in
        /// plain view that is much nearer. Null: it stays with the one it is after.
        /// </summary>
        DMDoll SomeoneMuchNearer(float now)
        {
            DMAwarenessSettings awareness = Profile.awareness;
            if (awareness.switchNearerShare <= 0f || target == null || now - targetSince < awareness.switchAfterSeconds || IsReaching)
            {
                return null;
            }
            Vector3 here = transform.position;
            float away = Vector3.Distance(Perception.LastKnown(target), here);
            return Perception.SpottedNearerThan(target, here, away * awareness.switchNearerShare);
        }

        /// <summary>Tests: search as if it had lost a doll at lastKnown heading that way (server).</summary>
        public void ServerSearchFrom(Vector3 lastKnown, Vector3 heading) => BeginSearch(lastKnown, heading, false, Profile.awareness.loseSightSeconds);

        /// <summary>Where it thinks the doll it looks for may be (pictures and tests).</summary>
        public DMWhereabouts Whereabouts => spots.Whereabouts;

        /// <summary>Tests: drop whatever it was doing and patrol (server).</summary>
        public void ServerResumePatrol() => ResumePatrol();

        /// <summary>Someone is over there: go and look, unless it is after someone already.</summary>
        protected override void OnHurt(Vector3 from)
        {
            if (State != DMMonsterState.Chase)
            {
                BeginSearch(ReachablePoint(from), Vector3.zero, false);
            }
        }

        void Inspect(DMHidingSpot spot, DMDoll doll)
        {
            chaseStallSince = 0f;
            spots.Clear();
            wardrobe.Begin(spot, doll);
        }

        /// <summary>Tests: go and open this wardrobe as if it had seen the doll climb in (server).</summary>
        public void ServerInspect(DMHidingSpot spot, DMDoll doll) => Inspect(spot, doll);

        /// <summary>Whatever it was doing is over: calm down and go on with the loop.</summary>
        internal void ResumePatrol()
        {
            Gaze.Staring = null;
            Gaze.StopSweeping();
            doubt.Forget();
            Gaze.RestartGlance(0.5f);
            bool afterHunt = State == DMMonsterState.Chase || State == DMMonsterState.Search;
            Perception.Calm();
            target = null;
            wardrobe.Stop();
            SetState(DMMonsterState.Patrol);
            if (afterHunt)
            {
                director.HuntEnded(name);
            }
            if (patrolPoints.Count == 0)
            {
                return;
            }
            // Continue from the nearest point rather than walking back across the house (unless the director picks).
            float best = float.MaxValue;
            for (int i = 0; i < patrolPoints.Count; ++i)
            {
                float d = (patrolPoints[i] - transform.position).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    patrolIndex = i;
                }
            }
            patrolIndex = director.NextPoint(patrolPoints, patrolIndex, name);
            pauseUntil = 0f;
            Go(patrolPoints[patrolIndex], Own.patrolSpeed);
        }

        protected override void ServerThink(float deltaTime)
        {
            float now = Time.time;
            director.Watch(transform.position, State == DMMonsterState.Chase, deltaTime);
            Watch();

            DMDoll seen = Perception.Look(sight, LookDirection, Alertness, deltaTime, IsStaring);
            // In a chase it stays with one doll while it can see it; lost that one for a second, it takes whoever is in plain view.
            bool lostTarget = target != null && seen != target && Perception.SecondsUnseen(target) > 1f;
            if (seen != null && (State != DMMonsterState.Chase || lostTarget))
            {
                BeginChase(seen);
            }
            else if (State == DMMonsterState.Chase && SomeoneMuchNearer(now) is DMDoll nearer)
            {
                Debug.Log($"[DreamMovers] {name}: someone else is much nearer, after them now");
                BeginChase(nearer);
            }

            switch (State)
            {
                case DMMonsterState.Patrol:
                    if (mimic != null)
                    {
                        mimic.TrySpeak();
                        Gaze.Staring = mimic.LurksToward;
                    }
                    if (Profile.awareness.investigates && Perception.Suspicion >= Profile.awareness.suspiciousAt)
                    {
                        doubt.Begin(Perception.MostNoticed);
                    }
                    else if (!OnBreather && traces != null && traces.Look(sight, LookDirection, now, out Vector3 place, out Vector3 way))
                    {
                        doubt.BeginTrace(place, way);
                    }
                    else if (patrolPoints.Count > 1 && IsMoveDone())
                    {
                        if (pauseUntil == 0f)
                        {
                            pauseUntil = now + Own.pausePerPoint;
                        }
                        else if (now >= pauseUntil)
                        {
                            pauseUntil = 0f;
                            if (!OnBreather && VisitsWhereItLost(now))
                            {
                                break;
                            }
                            patrolIndex = director.NextPoint(patrolPoints, (patrolIndex + 1) % patrolPoints.Count, name);
                            Go(patrolPoints[patrolIndex], Own.patrolSpeed);
                        }
                    }
                    break;

                case DMMonsterState.Suspicious:
                    doubt.ThinkSuspicious(now);
                    break;

                case DMMonsterState.Wary:
                    doubt.ThinkWary(now);
                    break;

                case DMMonsterState.Search:
                    if (IsInspecting)
                    {
                        wardrobe.Think(now);
                    }
                    else
                    {
                        spots.LookThrough(now);
                    }
                    break;

                case DMMonsterState.Chase:
                {
                    DMDoll chased = target;
                    if (chased == null || !chased.IsSpawned || chased.IsDowned)
                    {
                        ResumePatrol();
                        break;
                    }
                    if (chased.IsHiding && Perception.SecondsUnseen(chased) < 1f && chased.HidingSpot != null)
                    {
                        // It watched them climb in: a wardrobe is no hiding place from someone who saw you get in.
                        Inspect(chased.HidingSpot, chased);
                        break;
                    }
                    // Where they are and which way they are going is kept up by the looking around above.
                    bool sees = Perception.Sees(chased);
                    if (Perception.SecondsUnseen(chased) > Profile.awareness.loseSightSeconds)
                    {
                        // Lost them: check where they were last seen, then give up.
                        DMLearning.Saw(DMTrick.Losing, Perception.LastKnown(chased));
                        BeginSearch(Perception.LastKnown(chased), Perception.Heading(chased), false, Perception.SecondsUnseen(chased));
                        break;
                    }
                    // Standing still without being able to catch them: there is no way to them (under a desk, behind
                    // something it cannot walk through). Waiting would last forever, so search instead.
                    Vector3 flatVelocity = Velocity;
                    flatVelocity.y = 0f;
                    bool still = flatVelocity.magnitude < 0.2f;
                    bool stalled = still && !Reaches(chased);
                    // Out of sight it runs on the way they were going for a moment, not to the exact spot they vanished.
                    Vector3 believed = Perception.LastKnown(chased) + (sees ? Vector3.zero : Perception.Heading(chased) * Mathf.Min(Perception.SecondsUnseen(chased), 1f));
                    Gaze.Staring = believed;
                    chaseStallSince = stalled ? (chaseStallSince == 0f ? now : chaseStallSince) : 0f;
                    if (stalled && now - chaseStallSince > Profile.awareness.loseSightSeconds)
                    {
                        BeginSearch(Perception.LastKnown(chased), Vector3.zero, true);
                        break;
                    }
                    if (now - LastRepathTime > 0.4f)
                    {
                        LastRepathTime = now;
                        // Toward where it can actually stand: next to them if they are in view, else the last place it saw them.
                        Go(ReachablePoint(believed), Own.chaseSpeed, true);
                    }
                    CallOthers(false);
                    break;
                }

                default:
                    ResumePatrol();
                    break;
            }

            Turn(deltaTime);
            // In sixteenths: enough for a mark over its head, and not a message every tick.
            suspicion.Value = State == DMMonsterState.Chase || IsInspecting ? (byte)255 : (byte)(Mathf.RoundToInt(Perception.Suspicion * 15f) * 17);
            DMDoll about = State == DMMonsterState.Chase ? target : Perception.MostNoticed;
            noticing.Value = about != null ? about.OwnerClientId : ulong.MaxValue;
            Trace(now);
        }

        /// <summary>-dmbutlertrace: one line every 0.25 s with state, sight, timers and the move.</summary>
        void Trace(float now)
        {
            if (!trace || now - lastTraceTime < 0.25f)
            {
                return;
            }
            lastTraceTime = now;
            // The chased doll, or else any one, so the sight result is about the doll that matters.
            DMDoll doll = target != null ? target : DMDoll.All.Count > 0 ? DMDoll.All[0] : null;
            bool sees = CanSee(doll, out _, out string why);
            Debug.Log($"[ButlerTrace] t={now:0.00} state={State} age={StateAge:0.00} suspicion={suspicion.Value} spot={(doll != null ? Perception.SuspicionOf(doll) : 0f):0.00} sees={(sees ? 1 : 0)} ({why}) " +
                $"since-seen={(target != null ? Perception.SecondsUnseen(target) : -1f):0.00} last-known={(target != null ? Perception.LastKnown(target).ToString() : "-")} doll={(doll != null ? doll.transform.position.ToString() : "none")} " +
                $"{DescribeMove()} pos={transform.position} speed={Velocity.magnitude:0.00} search={spots.Index}/{spots.Count} inspect={(IsInspecting ? wardrobe.Spot.name : "-")} menace={Menace:0.00} breather={(OnBreather ? 1 : 0)} look={LookYaw:0}");
        }
    }
}
