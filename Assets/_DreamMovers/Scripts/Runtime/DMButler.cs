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
    /// After losing a doll it searches the spots around where it last saw it, the way it was heading first. A doll it
    /// watched climb into a wardrobe is not safe there: it walks up, waits, and opens the doors. A small director in
    /// it keeps the pressure even (as the director in Alien: Isolation does): after a long chase it patrols away from
    /// the players for a while and notices more slowly; after a long quiet spell it heads their way.
    /// Its head turns first and its body follows, both with a top speed and a soft start and stop.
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

        /// <summary>Turns with the look: the dish, the candle, the light and the eyes hang on it.</summary>
        Transform head;
        Transform eyes;
        /// <summary>Server: the head's real yaw against the body; the synced one follows in small steps.</summary>
        float headYaw;
        float headVelocity;
        float bodyVelocity;
        /// <summary>Clients: the synced yaw, smoothed between updates.</summary>
        float shownYaw;
        float shownVelocity;
        /// <summary>What it stares at; null: straight ahead with a glance to the sides.</summary>
        Vector3? staring;
        /// <summary>Ahead, one side, ahead, the other side.</summary>
        int glanceStep;
        float glanceLeft;
        float glanceSide = 1f;
        /// <summary>Glance target, -1..1 of the widest it looks now.</summary>
        float glance;
        /// <summary>Which way "ahead" is while it looks around on one spot.</summary>
        float sweepFrom;
        bool sweeping;
        /// <summary>The speed it was told to walk at; it slows down while its body still faces elsewhere.</summary>
        float walkSpeed;

        /// <summary>The doll it thinks it saw, and where.</summary>
        DMDoll suspect;
        Vector3 suspectPoint;
        Vector3 investigateGoal;
        bool investigating;
        int suspectTimes;
        bool watching;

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
        /// <summary>The doll it is after, or thinks it saw; null when calm (tests).</summary>
        public DMDoll Attention => State == DMMonsterState.Chase ? target : suspect;
        /// <summary>Head yaw against the body, degrees (left is negative).</summary>
        public float LookYaw => IsServer ? headYaw : lookYaw.Value;
        /// <summary>Flat direction its head faces.</summary>
        public override Vector3 LookDirection => Quaternion.Euler(0f, transform.eulerAngles.y + LookYaw, 0f) * Vector3.forward;

        protected override void Awake()
        {
            base.Awake();
            sight.Eye = eyes;
            // It turns its body itself, after its head.
            agent.updateRotation = false;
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
            head = new GameObject("Head").transform;
            head.SetParent(transform, false);
            head.localPosition = new Vector3(0f, 1.55f, 0f);
            AddPart("Dish", DMShape.Cylinder, new Vector3(0f, 0f, 64f), new Vector3(0.7f, 0.7f, 0.03f), Brass, 0.2f, 1f).transform.SetParent(head, true);
            AddPart("Cup", DMShape.Cylinder, new Vector3(0f, 0f, 78f), new Vector3(0.18f, 0.18f, 0.25f), Brass, 0.2f, 1f).transform.SetParent(head, true);
            AddPart("Candle", DMShape.Cylinder, new Vector3(0f, 0f, 100f), new Vector3(0.1f, 0.1f, 0.25f), Wax, 0.5f).transform.SetParent(head, true);
            AddPart("Flame", DMShape.Sphere, new Vector3(0f, 0f, 118f), new Vector3(0.07f, 0.07f, 0.13f), new Color(1f, 0.65f, 0.2f), 0.9f).transform.SetParent(head, true);

            // A stand-in until the model brings its own socket (an "Eyes" bone or empty on the head).
            eyes = new GameObject("Eyes").transform;
            eyes.SetParent(head, false);
            eyes.localPosition = new Vector3(0f, Profile.sight.eyeHeight - head.localPosition.y, Profile.sight.eyeForward);

            var lightObject = new GameObject("Candlelight");
            lightObject.transform.SetParent(head, false);
            lightObject.transform.localPosition = new Vector3(0f, 0.95f + 1.12f - head.localPosition.y, 0.12f);
            lightObject.transform.localRotation = Quaternion.Euler(LightPitch, 0f, 0f);
            candlelight = lightObject.AddComponent<Light>();
            candlelight.type = LightType.Spot;
            candlelight.range = Own.candleRange;
            candlelight.spotAngle = Own.candleHalfAngle * 2f;
            candlelight.innerSpotAngle = Own.candleHalfAngle * 1.2f;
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

        /// <summary>The head (and the candle and eyes on it) turns on every machine.</summary>
        void LateUpdate()
        {
            if (!IsSpawned || head == null)
            {
                return;
            }
            if (!IsServer)
            {
                shownYaw = Mathf.SmoothDampAngle(shownYaw, lookYaw.Value, ref shownVelocity, 0.06f);
                head.localRotation = Quaternion.Euler(0f, shownYaw, 0f);
            }
        }

        void SetHead(float yaw)
        {
            headYaw = yaw;
            head.localRotation = Quaternion.Euler(0f, yaw, 0f);
            // Small steps are not worth a message; the last one to come to rest is.
            if (Mathf.Abs(lookYaw.Value - yaw) > 1f || (Mathf.Abs(headVelocity) < 1f && !Mathf.Approximately(lookYaw.Value, yaw)))
            {
                lookYaw.Value = yaw;
            }
        }

        protected override void OnServerPlaced()
        {
            // Placed by a test: look straight ahead and start the glances over.
            headVelocity = bodyVelocity = 0f;
            staring = null;
            sweeping = false;
            SetHead(0f);
            RestartGlance(1f);
        }

        /// <summary>wait: how long it looks straight ahead first (s).</summary>
        void RestartGlance(float wait)
        {
            glanceStep = 0;
            glance = 0f;
            glanceLeft = wait;
            glanceSide = Random.value < 0.5f ? -1f : 1f;
        }

        /// <summary>
        /// Ahead, one side, ahead, the other side, never quite as far or as long as the last time. Which side comes first
        /// changes too, so it cannot be timed like a clock, yet both sides get their turn.
        /// </summary>
        void UpdateGlance(float deltaTime)
        {
            glanceLeft -= deltaTime;
            if (glanceLeft > 0f)
            {
                return;
            }
            glanceStep = (glanceStep + 1) % 4;
            if (glanceStep == 0)
            {
                glanceSide = Random.value < 0.5f ? -1f : 1f;
            }
            glance = glanceStep == 1 ? glanceSide : glanceStep == 3 ? -glanceSide : 0f;
            glance *= Random.Range(0.78f, 1f);
            glanceLeft = Random.Range(Own.glanceHoldSeconds.x, Own.glanceHoldSeconds.y);
        }

        /// <summary>Standing on a spot: look around it, wider than on a walk, the body coming along.</summary>
        void Sweep()
        {
            if (!sweeping)
            {
                sweeping = true;
                sweepFrom = transform.eulerAngles.y + headYaw;
                RestartGlance(0.3f);
            }
        }

        static float YawOf(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

        /// <summary>Walk there; see <see cref="Pose"/> for the turning.</summary>
        void Go(Vector3 goal, float speed, bool rightUpTo = false)
        {
            sweeping = false;
            walkSpeed = speed;
            MoveTo(goal, speed, rightUpTo);
        }

        /// <summary>
        /// Turns the head to what it looks at and the body to where it walks (or, standing, after the head). Both speed up
        /// and slow down softly and have a top speed; the head's is higher, so it leads.
        /// </summary>
        void Pose(float deltaTime)
        {
            if (IsReaching || deltaTime <= 0f)
            {
                // Reaching turns the whole body to the doll.
                headVelocity = bodyVelocity = 0f;
                return;
            }
            float boost = State == DMMonsterState.Chase ? Own.chaseTurnBoost : 1f;
            float body = transform.eulerAngles.y;
            Vector3 going = agent.desiredVelocity;
            going.y = 0f;
            bool walking = agent.hasPath && going.sqrMagnitude > 0.01f;
            float ahead = walking ? YawOf(going) : body;
            float gaze;
            Vector3 toward = staring.HasValue ? staring.Value - transform.position : Vector3.zero;
            toward.y = 0f;
            if (toward.sqrMagnitude > 0.04f)
            {
                gaze = YawOf(toward);
            }
            else
            {
                UpdateGlance(deltaTime);
                gaze = sweeping ? sweepFrom + glance * Own.sweepAngle : ahead + glance * Own.glanceAngle;
            }
            // Standing, only a look well to the side brings the body along (a glance on patrol does not).
            bool follows = !walking && (staring.HasValue || sweeping) && Mathf.Abs(Mathf.DeltaAngle(body, gaze)) > 8f;
            body = Mathf.SmoothDampAngle(body, follows ? gaze : ahead, ref bodyVelocity, Own.bodyTurnSmooth / boost, Own.bodyTurnSpeed * boost, deltaTime);
            transform.rotation = Quaternion.Euler(0f, body, 0f);
            float wanted = Mathf.Clamp(Mathf.DeltaAngle(body, gaze), -Own.headLimit, Own.headLimit);
            SetHead(Mathf.SmoothDamp(headYaw, wanted, ref headVelocity, Own.headTurnSmooth / boost, Own.headTurnSpeed * boost, deltaTime));
            // It does not slide sideways: slow while the body still turns to the way it goes.
            float off = Mathf.Abs(Mathf.DeltaAngle(body, ahead));
            agent.speed = walkSpeed * Mathf.Lerp(1f, 0.3f, Mathf.InverseLerp(35f, 110f, off));
        }

        protected override void OnMonsterStateChanged()
        {
            bool alarmed = State == DMMonsterState.Chase;
            bool uneasy = State == DMMonsterState.Suspicious || State == DMMonsterState.Wary || State == DMMonsterState.Search;
            candlelight.color = alarmed ? AlarmLight : uneasy ? Color.Lerp(CalmLight, AlarmLight, 0.35f) : CalmLight;
            candlelight.intensity = alarmed ? 6f : uneasy ? 4f : 3f;
        }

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
            Debug.Log($"[DreamMovers] {name}: {(unreachable ? "cannot reach the doll" : "lost sight of the doll")}, searching around {lastKnown}, it was heading {heading}");
            chaseStallSince = 0f;
            StopInspecting();
            SetState(DMMonsterState.Search);
            Perception.Calm();
            // The last place it saw the doll, not where the doll is now.
            search.Plan(Profile.search, lastKnown, ReachablePoint(lastKnown), unreachable ? Vector3.zero : DirectionOf(heading), agent.areaMask);
            searchIndex = 0;
            searchArrivedAt = 0f;
            staring = null;
            Go(search.Spots[0], Own.chaseSpeed);
        }

        /// <summary>Standing still tells no direction: then on past the spot, the way it is looking.</summary>
        Vector3 DirectionOf(Vector3 heading) => heading.magnitude < 0.3f ? LookDirection : heading;

        void BeginChase(DMDoll doll)
        {
            target = doll;
            Perception.Found(doll);
            StopInspecting();
            suspect = null;
            SetState(DMMonsterState.Chase);
            chaseStallSince = 0f;
            RingBell();
            Go(ReachablePoint(doll.transform.position), Own.chaseSpeed, true);
        }

        /// <summary>Half noticed something: stop and stare at it first.</summary>
        void BeginSuspicion(DMDoll doll)
        {
            suspect = doll;
            suspectPoint = Perception.LastKnown(doll);
            suspectTimes = Perception.Suspect(suspectPoint);
            investigating = false;
            sweeping = false;
            searchArrivedAt = 0f;
            pauseUntil = 0f;
            StopMoving();
            staring = suspectPoint;
            SetState(DMMonsterState.Suspicious);
            Debug.Log($"[DreamMovers] {name}: thinks it saw something at {suspectPoint} (time {suspectTimes} here)");
        }

        /// <summary>Nearly sure: look through the place, quicker to notice.</summary>
        void BeginWary()
        {
            SetState(DMMonsterState.Wary);
            watching = Perception.Sees(suspect);
            PlanAround(suspectPoint, suspect != null ? Perception.Heading(suspect) : Vector3.zero);
        }

        void PlanAround(Vector3 point, Vector3 heading)
        {
            search.Plan(Profile.search, point, ReachablePoint(point), DirectionOf(heading), agent.areaMask);
            searchIndex = 0;
            searchArrivedAt = 0f;
            staring = null;
            Go(search.Spots[0], Own.warySpeed);
        }

        /// <summary>The one it was checking on is out of view and another doll is in it: that one, not an empty spot.</summary>
        void FollowWhoShows()
        {
            if (Perception.Sees(suspect))
            {
                return;
            }
            DMDoll other = Perception.MostNoticedInView;
            if (other != null)
            {
                suspect = other;
            }
        }

        /// <summary>
        /// Stare Seconds of looking that way (its eyes stay on whatever still shows), a slow walk over, a look around, and
        /// back to the patrol. The meter goes on meanwhile: near full, or at a place that bothered it before, it gets wary.
        /// </summary>
        void ThinkSuspicious(float now)
        {
            FollowWhoShows();
            if (Perception.Sees(suspect))
            {
                suspectPoint = Perception.LastKnown(suspect);
                staring = suspectPoint;
            }
            bool stared = StateAge >= Own.stareSeconds;
            if (Perception.Suspicion >= Profile.awareness.alertAt || (stared && suspectTimes > 1))
            {
                BeginWary();
                return;
            }
            if (!stared)
            {
                return;
            }
            if (StateAge > Own.investigateMaxSeconds)
            {
                ResumePatrol();
                return;
            }
            if (!investigating || ((investigateGoal - suspectPoint).sqrMagnitude > 0.5f && now - lastRepathTime > 0.4f))
            {
                investigating = true;
                investigateGoal = suspectPoint;
                lastRepathTime = now;
                searchArrivedAt = 0f;
                Go(ReachablePoint(suspectPoint), Own.investigateSpeed);
                return;
            }
            if (!IsMoveDone())
            {
                return;
            }
            if (searchArrivedAt == 0f)
            {
                searchArrivedAt = now;
            }
            if (!Perception.Sees(suspect))
            {
                staring = null;
                Sweep();
            }
            if (now - searchArrivedAt > Own.investigateSeconds)
            {
                Debug.Log($"[DreamMovers] {name}: must have been nothing");
                ResumePatrol();
            }
        }

        /// <summary>Walks up to whoever it half sees; as soon as that is gone, looks through the spots around.</summary>
        void ThinkWary(float now)
        {
            FollowWhoShows();
            bool sees = Perception.Sees(suspect);
            if (sees)
            {
                suspectPoint = Perception.LastKnown(suspect);
                staring = suspectPoint;
                if (now - lastRepathTime > 0.4f)
                {
                    lastRepathTime = now;
                    Go(ReachablePoint(suspectPoint), Own.warySpeed);
                }
                if (StateAge > Profile.search.maxSeconds)
                {
                    ResumePatrol();
                }
            }
            else
            {
                if (watching)
                {
                    PlanAround(suspectPoint, suspect != null ? Perception.Heading(suspect) : Vector3.zero);
                }
                LookThroughSpots(now);
            }
            watching = sees;
        }

        /// <summary>One spot of the plan after the other: walk there, look around, on; then back to the patrol.</summary>
        void LookThroughSpots(float now)
        {
            if (IsMoveDone())
            {
                if (searchArrivedAt == 0f)
                {
                    searchArrivedAt = now;
                }
                Sweep();
            }
            float lookFor = searchIndex == 0 ? Profile.search.firstSpotSeconds : Profile.search.nextSpotSeconds;
            if (searchArrivedAt > 0f && now - searchArrivedAt > lookFor)
            {
                searchIndex++;
                searchArrivedAt = 0f;
                if (searchIndex < search.Spots.Count)
                {
                    Go(search.Spots[searchIndex], Own.warySpeed);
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
            Go(inspectFrom, Own.chaseSpeed, true);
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
            staring = null;
            sweeping = false;
            suspect = null;
            RestartGlance(0.5f);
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
            Go(patrolPoints[patrolIndex], Own.patrolSpeed);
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
            if (TryCatch() != null)
            {
                ResumePatrol();
                return;
            }

            // On a breather it notices half as fast; once uneasy, quicker.
            bool uneasy = State == DMMonsterState.Wary || State == DMMonsterState.Search;
            DMDoll seen = Perception.Look(sight, LookDirection, (OnBreather ? 0.5f : 1f) * (uneasy ? Profile.awareness.alertSensitivity : 1f), deltaTime);
            // In a chase it stays with one doll while it can see it; lost that one for a second, it takes whoever is in plain view.
            bool lostTarget = target != null && seen != target && Perception.SecondsUnseen(target) > 1f;
            if (seen != null && (State != DMMonsterState.Chase || lostTarget))
            {
                BeginChase(seen);
            }

            switch (State)
            {
                case DMMonsterState.Patrol:
                    if (Profile.awareness.investigates && Perception.Suspicion >= Profile.awareness.suspiciousAt)
                    {
                        BeginSuspicion(Perception.MostNoticed);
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
                            Go(patrolPoints[patrolIndex], Own.patrolSpeed);
                        }
                    }
                    break;

                case DMMonsterState.Suspicious:
                    ThinkSuspicious(now);
                    break;

                case DMMonsterState.Wary:
                    ThinkWary(now);
                    break;

                case DMMonsterState.Search:
                    if (inspecting != null)
                    {
                        InspectWardrobe(now);
                    }
                    else
                    {
                        LookThroughSpots(now);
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
                        BeginInspect(chased.HidingSpot, chased);
                        break;
                    }
                    // Where they are and which way they are going is kept up by the looking around above.
                    bool sees = Perception.Sees(chased);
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
                    // Out of sight it runs on the way they were going for a moment, not to the exact spot they vanished.
                    Vector3 believed = Perception.LastKnown(chased) + (sees ? Vector3.zero : Perception.Heading(chased) * Mathf.Min(Perception.SecondsUnseen(chased), 1f));
                    staring = believed;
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
                        Go(ReachablePoint(believed), Own.chaseSpeed, true);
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

            Pose(deltaTime);
            // In sixteenths: enough for a mark over its head, and not a message every tick.
            suspicion.Value = State == DMMonsterState.Chase || inspecting != null ? (byte)255 : (byte)(Mathf.RoundToInt(Perception.Suspicion * 15f) * 17);
            Trace(now);
        }

        /// <summary>
        /// At a wardrobe it saw the chased doll climb into: walk up, stand facing the doors for Inspect Seconds, then
        /// open them. Whoever it came for is put out in front (spotted: the chase and the bell start again); if they
        /// already left, or the doors cannot open, it gives up.
        /// </summary>
        void InspectWardrobe(float now)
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
            staring = inspecting.transform.position;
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
            BeginChase(doll);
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
                $"{DescribeMove()} pos={transform.position} speed={Velocity.magnitude:0.00} search={searchIndex}/{search.Spots.Count} inspect={(inspecting != null ? inspecting.name : "-")} menace={menace:0.00} breather={(OnBreather ? 1 : 0)} look={LookYaw:0}");
        }
    }
}
