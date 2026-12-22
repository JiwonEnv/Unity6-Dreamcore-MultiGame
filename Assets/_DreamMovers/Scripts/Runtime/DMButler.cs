using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Candlestick Butler: walks a patrol loop, glancing left and right, and its candle is a real spotlight that turns
    /// with its head and marks its sharp sight. It also notices, slowly, what moves at the side of its eye, and senses
    /// a doll right next to it in front or at its side. Behind its back is safe.
    /// A doll that stays in the light (with line of sight) for Spot Seconds is spotted: the butler rings its hand bell,
    /// which the bell horse hears from far away, and follows slower than a walking doll. Hiding behind furniture or a
    /// carried antique breaks line of sight.
    /// After losing a doll it searches a few spots around where it last saw it, the way it was heading first. A doll it
    /// watched climb into a wardrobe is not safe there: it walks up, waits, and opens the doors. A small director in
    /// it keeps the pressure even (as the director in Alien: Isolation does): after a long chase it patrols away from
    /// the players for a while and notices more slowly; after a long quiet spell it heads their way.
    /// Ported from the UE5 ADMButler (meters, m/s).
    /// </summary>
    public class DMButler : DMMonster
    {
        static readonly Color Velvet = new Color(0.42f, 0.04f, 0.06f);
        static readonly Color Brass = new Color(0.85f, 0.62f, 0.28f);
        static readonly Color Wax = new Color(0.95f, 0.92f, 0.82f);
        static readonly Color Shadow = new Color(0.07f, 0.06f, 0.06f);
        static readonly Color CalmLight = new Color(1f, 0.72f, 0.42f);
        static readonly Color AlarmLight = new Color(1f, 0.3f, 0.15f);

        [Tooltip("World patrol loop; set by the game mode on generated maps.")]
        [SerializeField] List<Vector3> patrolPoints = new List<Vector3>();

        readonly NetworkVariable<byte> suspicion = new NetworkVariable<byte>();
        /// <summary>Head (and candle) yaw against the body, degrees; the server turns it, everyone shows it.</summary>
        readonly NetworkVariable<float> lookYaw = new NetworkVariable<float>();

        DMButlerProfile Own => (DMButlerProfile)Profile;

        Light candlelight;
        int patrolIndex;
        float pauseUntil;
        DMDoll target;
        float lastBellTime = -100f;
        float lastRepathTime;
        /// <summary>When the butler started standing still in a chase without being able to catch (0 = moving or catching).</summary>
        float chaseStallSince;
        /// <summary>When the search walk reached its goal (0 = still walking); the look-around runs from then.</summary>
        float searchArrivedAt;
        /// <summary>Spots to search after losing a doll.</summary>
        readonly DMSearchPlanner search = new DMSearchPlanner();
        int searchIndex;
        /// <summary>A wardrobe it saw the chased doll climb into, and that doll (searching it, not the floor).</summary>
        DMHidingSpot inspecting;
        DMDoll inspectingFor;
        Vector3 inspectFrom;
        /// <summary>Director: 0..1, how hard the players have been pressed lately.</summary>
        float menace;
        float quietSince;
        float breatherUntil;
        float lastTraceTime;
        bool trace;
        /// <summary>Where in the glance cycle (ahead, left, ahead, right) the head is, in seconds.</summary>
        float glanceClock;

        /// <summary>The light leans this far down from where the head looks.</summary>
        const float LightPitch = 14f;

        public override string DisplayName => "촛대 집사";
        // About 190 cm: a head taller than the dolls' whole body.
        public override float Radius => 0.3f;
        public override float Height => 1.9f;
        /// <summary>0..1, how close it is to spotting someone. Drives the "?" over its head.</summary>
        public float Suspicion => suspicion.Value / 255f;
        public Light Candlelight => candlelight;
        /// <summary>Director pressure, 0..1 (tests and traces).</summary>
        public float Menace => menace;
        /// <summary>On a breather after a hard chase: patrolling away and noticing slower.</summary>
        public bool OnBreather => Time.time < breatherUntil;
        /// <summary>How many spots the current search covers (tests).</summary>
        public int SearchSpotCount => search.Spots.Count;
        /// <summary>Going to (or standing at) a wardrobe it saw someone climb into.</summary>
        public bool IsInspecting => inspecting != null;
        /// <summary>Head yaw against the body, degrees (left is negative).</summary>
        public float LookYaw => lookYaw.Value;
        /// <summary>Flat direction its head faces.</summary>
        public override Vector3 LookDirection => Quaternion.Euler(0f, transform.eulerAngles.y + lookYaw.Value, 0f) * Vector3.forward;

        protected override void Awake()
        {
            base.Awake();
            trace = DMArgs.Has("dmbutlertrace");
        }

        /// <summary>Before Spawn (server): the patrol loop in world space.</summary>
        public void SetPatrolPoints(List<Vector3> worldPoints) => patrolPoints = new List<Vector3>(worldPoints);

        protected override void BuildBody()
        {
            Vector3 thin = new Vector3(0.07f, 0.07f, 0.95f);
            AddPart("LegL", DMShape.Cylinder, new Vector3(0f, -12f, -47f), thin, Shadow);
            AddPart("LegR", DMShape.Cylinder, new Vector3(0f, 12f, -47f), thin, Shadow);
            AddPart("Coat", DMShape.Cylinder, new Vector3(0f, 0f, 25f), new Vector3(0.42f, 0.36f, 0.7f), Velvet, 0.85f);
            AddPart("WaxL", DMShape.Cylinder, new Vector3(10f, -20f, 5f), new Vector3(0.12f, 0.12f, 0.35f), Wax, 0.4f);
            AddPart("WaxR", DMShape.Cylinder, new Vector3(10f, 20f, 5f), new Vector3(0.12f, 0.12f, 0.35f), Wax, 0.4f);
            AddPart("ArmL", DMShape.Cylinder, new Vector3(12f, -30f, 25f), new Vector3(0.05f, 0.05f, 0.6f), Shadow, 0.6f, 0f, new Vector3(0f, 0f, -20f));
            AddPart("ArmR", DMShape.Cylinder, new Vector3(12f, 30f, 25f), new Vector3(0.05f, 0.05f, 0.6f), Shadow, 0.6f, 0f, new Vector3(0f, 0f, 20f));
            AddPart("BellL", DMShape.Cone, new Vector3(18f, -40f, -8f), Vector3.one * 0.14f, Brass, 0.2f, 1f);
            AddPart("BellR", DMShape.Cone, new Vector3(18f, 40f, -8f), Vector3.one * 0.14f, Brass, 0.2f, 1f);
            AddPart("Dish", DMShape.Cylinder, new Vector3(0f, 0f, 64f), new Vector3(0.7f, 0.7f, 0.03f), Brass, 0.2f, 1f);
            AddPart("Cup", DMShape.Cylinder, new Vector3(0f, 0f, 78f), new Vector3(0.18f, 0.18f, 0.25f), Brass, 0.2f, 1f);
            AddPart("Candle", DMShape.Cylinder, new Vector3(0f, 0f, 100f), new Vector3(0.1f, 0.1f, 0.25f), Wax, 0.5f);
            AddPart("Flame", DMShape.Sphere, new Vector3(0f, 0f, 118f), new Vector3(0.07f, 0.07f, 0.13f), new Color(1f, 0.65f, 0.2f), 0.9f);

            // The light is the sight: its first layer.
            DMSightSettings.Layer lit = Profile.sight.layers[0];
            var lightObject = new GameObject("Candlelight");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 0.95f + 1.12f, 0.12f);
            lightObject.transform.localRotation = Quaternion.Euler(LightPitch, 0f, 0f);
            candlelight = lightObject.AddComponent<Light>();
            candlelight.type = LightType.Spot;
            candlelight.range = lit.range;
            candlelight.spotAngle = lit.halfAngle * 2f;
            candlelight.innerSpotAngle = lit.halfAngle * 1.2f;
            candlelight.color = CalmLight;
            candlelight.intensity = 3f;
            candlelight.shadows = LightShadows.Soft;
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

        /// <summary>The candle turns with the head, on every machine.</summary>
        void LateUpdate()
        {
            if (candlelight != null)
            {
                candlelight.transform.localRotation = Quaternion.Euler(LightPitch, lookYaw.Value, 0f);
            }
        }

        protected override void OnServerPlaced()
        {
            // Placed by a test: look straight ahead and start the glance cycle over.
            lookYaw.Value = 0f;
            glanceClock = 0f;
        }

        /// <summary>
        /// On patrol it glances ahead, left, ahead, right (Glance Hold Seconds each); otherwise it looks straight
        /// ahead (a search already turns its whole body, a chase faces the doll).
        /// </summary>
        void UpdateGlance(float deltaTime)
        {
            float wanted = 0f;
            if (State == DMMonsterState.Patrol)
            {
                glanceClock = (glanceClock + deltaTime) % (Own.glanceHoldSeconds * 4f);
                int phase = Mathf.FloorToInt(glanceClock / Own.glanceHoldSeconds);
                wanted = phase == 1 ? -Own.glanceAngle : phase == 3 ? Own.glanceAngle : 0f;
            }
            else
            {
                glanceClock = 0f;
            }
            float speed = State == DMMonsterState.Patrol ? Own.glanceTurnSpeed : Own.glanceTurnSpeed * 2f;
            float yaw = Mathf.MoveTowards(lookYaw.Value, wanted, speed * deltaTime);
            if (!Mathf.Approximately(yaw, lookYaw.Value))
            {
                lookYaw.Value = yaw;
            }
        }

        protected override void OnMonsterStateChanged()
        {
            bool alarmed = State == DMMonsterState.Chase;
            candlelight.color = alarmed ? AlarmLight : CalmLight;
            candlelight.intensity = alarmed ? 6f : 3f;
        }

        /// <summary>
        /// Senses the doll at all: in the light, in its side vision, or right next to it (not behind); and not blocked (walls,
        /// furniture, carried antiques).
        /// </summary>
        public bool CanSee(DMDoll doll) => SightRateOf(doll) > 0f;

        public bool CanSee(DMDoll doll, out float distance, out string why) => sight.RateOf(doll, LookDirection, out distance, out why, true) > 0f;

        /// <summary>How fast it would notice the doll: 1 in the light, less at the side or crouched next to it, 0 unseen (tests).</summary>
        public float SightRateOf(DMDoll doll) => sight.RateOf(doll, LookDirection, out _);

        void RingBell()
        {
            lastBellTime = Time.time;
            DMNoise.Report(transform.position, Own.bellRadius, gameObject, DMNoiseKind.Bell);
            DMSounds.PlayForEveryone(DMSoundCue.ButlerBell, transform.position + Vector3.up);
        }

        /// <summary>
        /// Walk to the last known spot (or the nearest walkable point to it) and look around; then, unless the doll was
        /// out of reach rather than lost, a spot ahead of it the way it was going and one to the side.
        /// </summary>
        void BeginSearch(Vector3 lastKnown, Vector3 heading, bool unreachable)
        {
            if (unreachable)
            {
                Perception.GiveUpOn(lastKnown);
            }
            Debug.Log($"[DreamMovers] {name}: {(unreachable ? "cannot reach the doll" : "lost sight of the doll")}, searching around {lastKnown}");
            chaseStallSince = 0f;
            StopInspecting();
            SetState(DMMonsterState.Search);
            Perception.Calm();
            // The last place it saw the doll, not where the doll is now.
            search.Plan(Profile.search, lastKnown, ReachablePoint(lastKnown), unreachable ? Vector3.zero : heading, agent.areaMask);
            searchIndex = 0;
            searchArrivedAt = 0f;
            MoveTo(search.Spots[0], Own.chaseSpeed);
        }

        /// <summary>Tests: search as if it had lost a doll at lastKnown heading that way (server).</summary>
        public void ServerSearchFrom(Vector3 lastKnown, Vector3 heading) => BeginSearch(lastKnown, heading, false);

        /// <summary>Saw the chased doll climb into a wardrobe: go and open it.</summary>
        void BeginInspect(DMHidingSpot spot, DMDoll doll)
        {
            Debug.Log($"[DreamMovers] {name}: saw {doll.name} climb into {spot.name}, going to open it");
            inspecting = spot;
            inspectingFor = doll;
            search.Clear();
            searchIndex = 0;
            searchArrivedAt = 0f;
            chaseStallSince = 0f;
            SetState(DMMonsterState.Search);
            // Far enough back that the doors' exit spots (up to 1 m out) are free for whoever it pulls out, and out of
            // its own reach of them: pulled out, a doll gets a head start, not a grab.
            inspectFrom = ReachablePoint(spot.transform.TransformPoint(new Vector3(0f, 0f, spot.Size.z * 0.5f + 2.2f)));
            MoveTo(inspectFrom, Own.chaseSpeed, true);
        }

        /// <summary>Tests: drop whatever it was doing and patrol (server).</summary>
        public void ServerResumePatrol() => ResumePatrol();

        /// <summary>Tests: go and open this wardrobe as if it had seen the doll climb in (server).</summary>
        public void ServerInspect(DMHidingSpot spot, DMDoll doll) => BeginInspect(spot, doll);

        void StopInspecting()
        {
            inspecting = null;
            inspectingFor = null;
        }

        void ResumePatrol()
        {
            bool afterHunt = State == DMMonsterState.Chase || State == DMMonsterState.Search;
            Perception.Calm();
            target = null;
            StopInspecting();
            SetState(DMMonsterState.Patrol);
            if (afterHunt && menace > Own.breatherAbove)
            {
                // Director: that was a lot. Back off for a while.
                breatherUntil = Time.time + Own.breatherSeconds;
                Debug.Log($"[DreamMovers] {name}: pressure {menace:0.00} after the hunt, taking a {Own.breatherSeconds:0} s breather away from the players");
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
            patrolIndex = DirectedPatrolPoint(patrolIndex);
            pauseUntil = 0f;
            MoveTo(patrolPoints[patrolIndex], Own.patrolSpeed);
        }

        /// <summary>
        /// Director: the patrol point to head for next. On a breather, the one farthest from every doll; after a long
        /// quiet spell, once, the one nearest a doll; otherwise the given one (the loop goes on).
        /// </summary>
        int DirectedPatrolPoint(int planned)
        {
            if (patrolPoints.Count < 2 || DMDoll.All.Count == 0)
            {
                return planned;
            }
            bool breather = OnBreather;
            bool seek = !breather && quietSince > 0f && Time.time - quietSince > Own.quietSeconds;
            if (!breather && !seek)
            {
                return planned;
            }
            int chosen = planned;
            float bestScore = breather ? float.MinValue : float.MaxValue;
            for (int i = 0; i < patrolPoints.Count; ++i)
            {
                float nearest = float.MaxValue;
                foreach (DMDoll doll in DMDoll.All)
                {
                    // Hidden dolls do not count: it has no way of knowing where they are.
                    if (!doll.IsHiding && !doll.IsDowned)
                    {
                        nearest = Mathf.Min(nearest, (doll.transform.position - patrolPoints[i]).sqrMagnitude);
                    }
                }
                if (nearest == float.MaxValue)
                {
                    return planned;
                }
                if (breather ? nearest > bestScore : nearest < bestScore)
                {
                    bestScore = nearest;
                    chosen = i;
                }
            }
            if (seek)
            {
                // Once per quiet spell.
                quietSince = Time.time;
                Debug.Log($"[DreamMovers] {name}: quiet for {Own.quietSeconds:0} s, heading toward the players");
            }
            return chosen;
        }

        /// <summary>Director: pressure rises while chasing or close to a doll, and fades slowly otherwise.</summary>
        void UpdateMenace(float deltaTime, float now)
        {
            float nearest = float.MaxValue;
            foreach (DMDoll doll in DMDoll.All)
            {
                if (!doll.IsHiding && !doll.IsDowned)
                {
                    nearest = Mathf.Min(nearest, Vector3.Distance(doll.transform.position, transform.position));
                }
            }
            if (State == DMMonsterState.Chase)
            {
                menace += deltaTime / 20f;
            }
            else if (nearest < 6f)
            {
                menace += deltaTime / 40f;
            }
            else
            {
                menace -= deltaTime / 60f;
            }
            menace = Mathf.Clamp01(menace);
            if (menace < 0.1f)
            {
                if (quietSince == 0f)
                {
                    quietSince = now;
                }
            }
            else
            {
                quietSince = 0f;
            }
        }

        protected override void ServerThink(float deltaTime)
        {
            float now = Time.time;
            UpdateMenace(deltaTime, now);
            UpdateGlance(deltaTime);
            if (TryCatch() != null)
            {
                ResumePatrol();
                return;
            }

            switch (State)
            {
                case DMMonsterState.Patrol:
                case DMMonsterState.Search:
                {
                    // On a breather it notices half as fast.
                    DMDoll seen = Perception.Look(sight, LookDirection, OnBreather ? 0.5f : 1f, deltaTime);
                    if (seen != null)
                    {
                        target = seen;
                        Perception.Found(seen);
                        StopInspecting();
                        SetState(DMMonsterState.Chase);
                        chaseStallSince = 0f;
                        RingBell();
                        MoveTo(ReachablePoint(seen.transform.position), Own.chaseSpeed, true);
                        break;
                    }

                    if (State == DMMonsterState.Search && inspecting != null)
                    {
                        InspectWardrobe(deltaTime, now);
                    }
                    else if (State == DMMonsterState.Search)
                    {
                        if (IsMoveDone())
                        {
                            // At the spot: turn the candle around it, then on to the next spot or give up.
                            if (searchArrivedAt == 0f)
                            {
                                searchArrivedAt = now;
                            }
                            transform.Rotate(0f, Own.searchTurnSpeed * deltaTime, 0f, Space.World);
                        }
                        float lookFor = searchIndex == 0 ? Profile.search.firstSpotSeconds : Profile.search.nextSpotSeconds;
                        if (searchArrivedAt > 0f && now - searchArrivedAt > lookFor)
                        {
                            searchIndex++;
                            searchArrivedAt = 0f;
                            if (searchIndex < search.Spots.Count)
                            {
                                MoveTo(search.Spots[searchIndex], Own.patrolSpeed);
                            }
                            else
                            {
                                ResumePatrol();
                            }
                        }
                        // Spots that turn out to be out of reach: never wait on them forever.
                        else if (StateAge > Profile.search.maxSeconds)
                        {
                            ResumePatrol();
                        }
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
                            patrolIndex = DirectedPatrolPoint((patrolIndex + 1) % patrolPoints.Count);
                            MoveTo(patrolPoints[patrolIndex], Own.patrolSpeed);
                        }
                    }
                    break;
                }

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
                        BeginInspect(chased.HidingSpot, chased);
                        break;
                    }
                    bool sees = CanSee(chased);
                    if (sees)
                    {
                        // Where they are and which way they are going (for where to search if they get away).
                        Perception.KeepSeeing(chased);
                    }
                    if (Perception.SecondsUnseen(chased) > Profile.awareness.loseSightSeconds)
                    {
                        // Lost them: check where they were last seen, then give up.
                        BeginSearch(Perception.LastKnown(chased), Perception.Heading(chased), false);
                        break;
                    }
                    // Standing still without being able to catch them: there is no way to them (under a desk, behind
                    // something it cannot walk through). Waiting would last forever, so search instead.
                    Vector3 flatVelocity = Velocity;
                    flatVelocity.y = 0f;
                    bool still = flatVelocity.magnitude < 0.2f;
                    bool stalled = still && !CanCatch(chased);
                    if (still)
                    {
                        // Standing still in a chase it faces the doll (or where it last saw it), candle first.
                        Vector3 toward = (sees ? chased.transform.position : Perception.LastKnown(chased)) - transform.position;
                        toward.y = 0f;
                        if (toward.sqrMagnitude > 0.0001f)
                        {
                            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toward), 270f * deltaTime);
                        }
                    }
                    chaseStallSince = stalled ? (chaseStallSince == 0f ? now : chaseStallSince) : 0f;
                    if (stalled && now - chaseStallSince > Profile.awareness.loseSightSeconds)
                    {
                        BeginSearch(Perception.LastKnown(chased), Vector3.zero, true);
                        break;
                    }
                    if (now - lastRepathTime > 0.4f)
                    {
                        lastRepathTime = now;
                        // Toward where it can actually stand: next to them if they are in view, else the last place it saw them.
                        MoveTo(ReachablePoint(sees ? chased.transform.position : Perception.LastKnown(chased)), Own.chaseSpeed, true);
                    }
                    if (now - lastBellTime > Own.bellInterval)
                    {
                        RingBell();
                    }
                    break;
                }

                default:
                    ResumePatrol();
                    break;
            }

            suspicion.Value = State == DMMonsterState.Chase || inspecting != null ? (byte)255 : (byte)(Perception.Suspicion * 255f);
            Trace(now);
        }

        /// <summary>
        /// At a wardrobe it saw the chased doll climb into: walk up, stand facing the doors for Inspect Seconds, then
        /// open them. Whoever it came for is put out in front (spotted: the chase and the bell start again); if they
        /// already left, or the doors cannot open, it gives up.
        /// </summary>
        void InspectWardrobe(float deltaTime, float now)
        {
            if (inspecting == null || !inspecting.IsSpawned || StateAge > Profile.search.maxSeconds)
            {
                ResumePatrol();
                return;
            }
            if (!IsMoveDone())
            {
                return;
            }
            Vector3 off = transform.position - inspectFrom;
            off.y = 0f;
            if (off.magnitude > 0.8f)
            {
                // The way there failed or ended short: it does not open doors from across the room.
                Debug.Log($"[DreamMovers] {name}: could not get to {inspecting.name}, giving up");
                ResumePatrol();
                return;
            }
            if (searchArrivedAt == 0f)
            {
                searchArrivedAt = now;
            }
            Vector3 toward = inspecting.transform.position - transform.position;
            toward.y = 0f;
            if (toward.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toward), 180f * deltaTime);
            }
            if (now - searchArrivedAt < Own.inspectSeconds)
            {
                return;
            }
            DMDoll doll = inspectingFor;
            DMHidingSpot spot = inspecting;
            StopInspecting();
            if (doll == null || !doll.IsSpawned || doll.HidingSpot != spot || !spot.Leave(doll))
            {
                Debug.Log($"[DreamMovers] {name}: nobody to pull out of {spot.name}, giving up");
                ResumePatrol();
                return;
            }
            Debug.Log($"[DreamMovers] {name}: opened {spot.name} and found {doll.name}");
            doll.ServerTellOwner("집사가 서랍장 문을 열었다!");
            target = doll;
            Perception.Found(doll);
            SetState(DMMonsterState.Chase);
            chaseStallSince = 0f;
            RingBell();
            MoveTo(ReachablePoint(doll.transform.position), Own.chaseSpeed, true);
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
                $"{DescribeMove()} pos={transform.position} speed={Velocity.magnitude:0.00} search={searchIndex}/{search.Spots.Count} inspect={(inspecting != null ? inspecting.name : "-")} menace={menace:0.00} breather={(OnBreather ? 1 : 0)} look={lookYaw.Value:0}");
        }
    }
}
