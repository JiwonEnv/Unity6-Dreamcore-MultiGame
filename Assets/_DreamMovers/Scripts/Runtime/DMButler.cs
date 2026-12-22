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

        [SerializeField] float sightRange = 10f;
        [Tooltip("Half angle of the light cone, in degrees (left and right of where its head looks).")]
        [SerializeField] float sightHalfAngle = 32f;
        [Header("Sight around the light")]
        [Tooltip("Half angle (degrees) of the side vision outside the light: it notices there, but slowly.")]
        [SerializeField] float peripheralHalfAngle = 60f;
        [Tooltip("How far (m) the side vision reaches.")]
        [SerializeField] float peripheralRange = 6f;
        [Tooltip("How fast the side vision fills the spot meter, against the light (1).")]
        [SerializeField] float peripheralRate = 0.35f;
        [Tooltip("Closer than this (m, flat) it senses a doll in front of it or at its side, unless something is in between.")]
        [SerializeField] float nearRadius = 1.5f;
        [Tooltip("Half angle (degrees) of that close sense from where its head looks: the sides count, behind it does not.")]
        [SerializeField] float nearHalfAngle = 100f;
        [Tooltip("How fast it notices a crouched doll that close, against a standing one (1).")]
        [SerializeField] float nearCrouchedRate = 0.5f;
        [Tooltip("How far down (degrees) it can look from its eyes: down to its own feet.")]
        [SerializeField] float lookDownLimit = 75f;
        [Tooltip("How far up (degrees) it can look from its eyes.")]
        [SerializeField] float lookUpLimit = 35f;
        [Header("Glancing on patrol")]
        [Tooltip("How far (degrees) it turns its head left and right on patrol, the candle with it.")]
        [SerializeField] float glanceAngle = 55f;
        [Tooltip("Seconds it holds each look (ahead, left, ahead, right).")]
        [SerializeField] float glanceHoldSeconds = 1.5f;
        [Tooltip("Degrees per second its head turns.")]
        [SerializeField] float glanceTurnSpeed = 150f;
        [Tooltip("Seconds in the light before being spotted (faster up close).")]
        [SerializeField] float spotSeconds = 0.6f;
        [SerializeField] float loseSightSeconds = 3f;
        [SerializeField] float patrolSpeed = 1.4f;
        [Tooltip("Slower than a walking doll (3.3): being seen is a chase you can win.")]
        [SerializeField] float chaseSpeed = 2.7f;
        [SerializeField] float bellRadius = 40f;
        [SerializeField] float bellInterval = 5f;
        [SerializeField] float pausePerPoint = 1.5f;
        [SerializeField] float searchSeconds = 3f;
        [Tooltip("A search (all its spots) that takes this long ends anyway, back to patrol.")]
        [SerializeField] float maxSearchSeconds = 20f;
        [Tooltip("Seconds it looks around at each search spot after the first.")]
        [SerializeField] float searchSecondsPerSpot = 1.5f;
        [Tooltip("How far ahead (m) of where it lost the doll, the way the doll was going, it looks next.")]
        [SerializeField] float searchAhead = 3f;
        [Tooltip("How far to the side (m) of where it lost the doll it looks last.")]
        [SerializeField] float searchAside = 2.5f;
        [Tooltip("Seconds it stands at a wardrobe it saw a doll climb into before opening it.")]
        [SerializeField] float inspectSeconds = 2f;
        [Header("Director (pacing)")]
        [Tooltip("Pressure above this when a chase ends: a breather follows.")]
        [SerializeField] float breatherAbove = 0.7f;
        [Tooltip("Seconds of the breather: it patrols away from the players and notices at half speed.")]
        [SerializeField] float breatherSeconds = 25f;
        [Tooltip("Seconds of no pressure after which it heads toward the players once.")]
        [SerializeField] float quietSeconds = 60f;
        [Tooltip("Degrees per second it turns at the end of a search, sweeping the candle around the spot.")]
        [SerializeField] float searchTurnSpeed = 90f;
        [Tooltip("World patrol loop; set by the game mode on generated maps.")]
        [SerializeField] List<Vector3> patrolPoints = new List<Vector3>();

        readonly NetworkVariable<byte> suspicion = new NetworkVariable<byte>();
        /// <summary>Head (and candle) yaw against the body, degrees; the server turns it, everyone shows it.</summary>
        readonly NetworkVariable<float> lookYaw = new NetworkVariable<float>();
        readonly List<Vector3> points = new List<Vector3>();

        Light candlelight;
        int patrolIndex;
        float pauseUntil;
        float spotProgress;
        DMDoll target;
        Vector3 lastKnownLocation;
        float lastSeenTime;
        float lastBellTime = -100f;
        float lastRepathTime;
        /// <summary>When the butler started standing still in a chase without being able to catch (0 = moving or catching).</summary>
        float chaseStallSince;
        /// <summary>
        /// A spot it gave up on because it could see a doll there but not reach it (under furniture, behind a barrier).
        /// Dolls on that spot are left alone for <see cref="UnreachableIgnoreSeconds"/> (or until nobody is there any
        /// more), so it does not loop chase, bell, give up; after that it looks again (GDD 4.8).
        /// </summary>
        Vector3 unreachableSpot;
        bool hasUnreachableSpot;
        float unreachableSince;
        const float UnreachableIgnoreSeconds = 10f;
        /// <summary>When the search walk reached its goal (0 = still walking); the look-around runs from then.</summary>
        float searchArrivedAt;
        /// <summary>Spots to search after losing a doll, in order (the last known spot first).</summary>
        readonly List<Vector3> searchSpots = new List<Vector3>();
        UnityEngine.AI.NavMeshPath searchPath;
        int searchIndex;
        /// <summary>Where the chased doll was heading when last seen (flat, m/s).</summary>
        Vector3 lastKnownHeading;
        Vector3 previousSeenAt;
        float previousSeenTime = -1f;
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

        /// <summary>Its eyes, just under the top of its head: it looks from there, the candle only lights the way.</summary>
        const float EyeHeight = 1.78f;
        /// <summary>The light leans this far down from where the head looks.</summary>
        const float LightPitch = 14f;

        public override string DisplayName => "촛대 집사";
        // About 190 cm: a head taller than the dolls' whole body.
        public override float Radius => 0.3f;
        public override float Height => 1.9f;
        /// <summary>0..1, how close it is to spotting someone. Drives the "?" over its head.</summary>
        public float Suspicion => suspicion.Value / 255f;
        public Light Candlelight => candlelight;
        public float SightRange => sightRange;
        /// <summary>Director pressure, 0..1 (tests and traces).</summary>
        public float Menace => menace;
        /// <summary>On a breather after a hard chase: patrolling away and noticing slower.</summary>
        public bool OnBreather => Time.time < breatherUntil;
        /// <summary>How many spots the current search covers (tests).</summary>
        public int SearchSpotCount => searchSpots.Count;
        /// <summary>Going to (or standing at) a wardrobe it saw someone climb into.</summary>
        public bool IsInspecting => inspecting != null;
        /// <summary>Head yaw against the body, degrees (left is negative).</summary>
        public float LookYaw => lookYaw.Value;
        /// <summary>Flat direction its head faces.</summary>
        public Vector3 LookDirection => Quaternion.Euler(0f, transform.eulerAngles.y + lookYaw.Value, 0f) * Vector3.forward;
        /// <summary>Its eyes in the world.</summary>
        public Vector3 EyePosition => transform.position + Vector3.up * EyeHeight + LookDirection * 0.1f;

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

            // The light is the sight: keep them in sync with the tuning values.
            var lightObject = new GameObject("Candlelight");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 0.95f + 1.12f, 0.12f);
            lightObject.transform.localRotation = Quaternion.Euler(LightPitch, 0f, 0f);
            candlelight = lightObject.AddComponent<Light>();
            candlelight.type = LightType.Spot;
            candlelight.range = sightRange;
            candlelight.spotAngle = sightHalfAngle * 2f;
            candlelight.innerSpotAngle = sightHalfAngle * 1.2f;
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
                glanceClock = (glanceClock + deltaTime) % (glanceHoldSeconds * 4f);
                int phase = Mathf.FloorToInt(glanceClock / glanceHoldSeconds);
                wanted = phase == 1 ? -glanceAngle : phase == 3 ? glanceAngle : 0f;
            }
            else
            {
                glanceClock = 0f;
            }
            float speed = State == DMMonsterState.Patrol ? glanceTurnSpeed : glanceTurnSpeed * 2f;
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
        public bool CanSee(DMDoll doll) => SightRate(doll, out _, out _, false) > 0f;

        public bool CanSee(DMDoll doll, out float distance, out string why) => SightRate(doll, out distance, out why, true) > 0f;

        /// <summary>How fast it would notice the doll: 1 in the light, less at the side or crouched next to it, 0 unseen (tests).</summary>
        public float SightRateOf(DMDoll doll) => SightRate(doll, out _, out _, false);

        /// <summary>
        /// How fast the doll fills its spot meter: 1 in the light, Peripheral Rate in its side vision, 1 (or Near
        /// Crouched Rate) within Near Radius in front or at its side (Near Half Angle; behind it is safe); 0 when it
        /// cannot see any exposed point of the doll.
        /// It looks from its eyes, from Look Down Limit below to Look Up Limit above, so a doll at its feet is no longer
        /// under the light. explain: build the reason text (traces and tests only; it allocates).
        /// </summary>
        float SightRate(DMDoll doll, out float distance, out string why, bool explain)
        {
            distance = 0f;
            why = null;
            if (doll == null || doll.IsDowned || doll.IsHiding)
            {
                if (explain)
                {
                    why = "no doll, down or in a wardrobe";
                }
                return 0f; // a closed wardrobe blocks the candlelight
            }
            if (DMSafeZone.Contains(doll.Center))
            {
                if (explain)
                {
                    why = "in a safe zone";
                }
                return 0f;
            }
            Vector3 eye = EyePosition;
            float reach = Mathf.Max(sightRange, peripheralRange, nearRadius);
            // Cheap first: a doll well beyond its sight needs no body points or rays.
            if ((doll.Center - eye).sqrMagnitude > (reach + 1f) * (reach + 1f))
            {
                if (explain)
                {
                    why = $"out of range {(doll.Center - eye).magnitude:0.0}";
                }
                return 0f;
            }
            Vector3 look = LookDirection;
            // The eyes, and any part of the body that is not under something (a doll half under a desk shows the other half).
            doll.GetExposedPoints(points);
            string last = string.Empty;
            string how = null;
            float best = 0f;
            foreach (Vector3 point in points)
            {
                Vector3 toTarget = point - eye;
                float d = toTarget.magnitude;
                Vector3 flat = new Vector3(toTarget.x, 0f, toTarget.z);
                float flatDistance = flat.magnitude;
                float aside = flatDistance < 0.01f ? 0f : Vector3.Angle(flat, look);
                float pitch = Mathf.Atan2(toTarget.y, flatDistance) * Mathf.Rad2Deg;
                bool inView = pitch >= -lookDownLimit && pitch <= lookUpLimit;
                float rate = 0f;
                string kind = null;
                if (inView && d <= sightRange && aside <= sightHalfAngle)
                {
                    rate = 1f;
                    kind = "light";
                }
                else if (inView && d <= peripheralRange && aside <= peripheralHalfAngle)
                {
                    rate = peripheralRate;
                    kind = "side";
                }
                Vector3 fromFeet = point - transform.position;
                fromFeet.y = 0f;
                // Next to it, in front or at its side (measured from its feet, so a doll at its toes counts); not behind.
                if (fromFeet.magnitude <= nearRadius && (fromFeet.sqrMagnitude < 0.0001f || Vector3.Angle(fromFeet, look) <= nearHalfAngle))
                {
                    float near = doll.IsCrouched ? nearCrouchedRate : 1f;
                    if (near > rate)
                    {
                        rate = near;
                        kind = "near";
                    }
                }
                if (rate <= best)
                {
                    if (explain && rate == 0f)
                    {
                        last = d > reach ? $"out of range {d:0.0}" : $"outside its view ({aside:0} deg aside, {pitch:0} deg up, {d:0.0} m)";
                    }
                    continue;
                }
                if (DMPhysics.Linecast(eye, point, transform, out RaycastHit hit) && !hit.collider.transform.IsChildOf(doll.transform))
                {
                    if (explain)
                    {
                        last = $"blocked by {hit.collider.name} at {hit.point}";
                    }
                    continue; // behind a wall, furniture or a carried antique
                }
                best = rate;
                distance = d;
                how = kind;
                if (best >= 1f)
                {
                    break;
                }
            }
            if (explain)
            {
                why = best > 0f
                    ? $"visible ({how}, rate {best:0.00}): eyes {eye}, {distance:0.0} m ({points.Count} points exposed)"
                    : points.Count == 0 ? "fully under cover (no exposed point)" : $"{last} ({points.Count} points exposed)";
            }
            return best;
        }

        /// <summary>The doll it notices fastest (rate, then nearest), or null.</summary>
        DMDoll FindVisibleDoll(out float distance, out float rate)
        {
            DMDoll best = null;
            distance = float.MaxValue;
            rate = 0f;
            bool anyoneOnSpot = false;
            if (hasUnreachableSpot && Time.time - unreachableSince >= UnreachableIgnoreSeconds)
            {
                // Long enough: whoever is still there (or came there since) is seen again.
                hasUnreachableSpot = false;
            }
            foreach (DMDoll doll in DMDoll.All)
            {
                // Still at the spot it gave up on: it already knows it cannot get there.
                if (hasUnreachableSpot && IsOnUnreachableSpot(doll))
                {
                    anyoneOnSpot = true;
                    continue;
                }
                float r = SightRate(doll, out float d, out _, false);
                if (r > 0f && (r > rate || (r == rate && d < distance)))
                {
                    best = doll;
                    distance = d;
                    rate = r;
                }
            }
            if (hasUnreachableSpot && !anyoneOnSpot)
            {
                // Everyone left the spot: back to normal.
                hasUnreachableSpot = false;
            }
            return best;
        }

        bool IsOnUnreachableSpot(DMDoll doll)
        {
            Vector3 flat = doll.transform.position - unreachableSpot;
            flat.y = 0f;
            return flat.magnitude < 1f;
        }

        void RingBell()
        {
            lastBellTime = Time.time;
            DMNoise.Report(transform.position, bellRadius, gameObject);
            DMSounds.PlayForEveryone(DMSoundCue.ButlerBell, transform.position + Vector3.up);
        }

        /// <summary>
        /// Walk to the last known spot (or the nearest walkable point to it) and look around; then, unless the doll was
        /// out of reach rather than lost, a spot ahead of it the way it was going and one to the side.
        /// </summary>
        void BeginSearch(bool unreachable)
        {
            if (unreachable)
            {
                unreachableSpot = lastKnownLocation;
                hasUnreachableSpot = true;
                unreachableSince = Time.time;
            }
            Debug.Log($"[DreamMovers] {name}: {(unreachable ? "cannot reach the doll" : "lost sight of the doll")}, searching around {lastKnownLocation}");
            chaseStallSince = 0f;
            StopInspecting();
            SetState(DMMonsterState.Search);
            spotProgress = 0f;
            // The last place it saw the doll, not where the doll is now.
            PlanSearch(lastKnownLocation, unreachable ? Vector3.zero : lastKnownHeading);
            searchIndex = 0;
            searchArrivedAt = 0f;
            MoveTo(searchSpots[0], chaseSpeed);
        }

        void PlanSearch(Vector3 lastKnown, Vector3 heading)
        {
            searchSpots.Clear();
            searchSpots.Add(ReachablePoint(lastKnown));
            heading.y = 0f;
            if (heading.magnitude < 0.3f)
            {
                return;
            }
            Vector3 ahead = heading.normalized;
            Vector3 aside = Vector3.Cross(Vector3.up, ahead) * (Random.value < 0.5f ? -1f : 1f);
            AddSearchSpot(lastKnown + ahead * searchAhead);
            AddSearchSpot(lastKnown + aside * searchAside);
        }

        /// <summary>Adds a spot to search if it can be walked to (not behind a wall, no long detour) and is not a repeat.</summary>
        void AddSearchSpot(Vector3 wanted)
        {
            if (!UnityEngine.AI.NavMesh.SamplePosition(wanted, out UnityEngine.AI.NavMeshHit hit, 1.5f, agent.areaMask))
            {
                return;
            }
            Vector3 spot = hit.position;
            searchPath ??= new UnityEngine.AI.NavMeshPath();
            if (!UnityEngine.AI.NavMesh.CalculatePath(searchSpots[0], spot, agent.areaMask, searchPath)
                || searchPath.status != UnityEngine.AI.NavMeshPathStatus.PathComplete)
            {
                return;
            }
            float walk = 0f;
            for (int i = 1; i < searchPath.corners.Length; i++)
            {
                walk += Vector3.Distance(searchPath.corners[i - 1], searchPath.corners[i]);
            }
            if (walk > Vector3.Distance(searchSpots[0], spot) * 2.5f + 1f)
            {
                // Next door by a long way round: not where the doll went.
                return;
            }
            foreach (Vector3 other in searchSpots)
            {
                if ((other - spot).sqrMagnitude < 1.2f * 1.2f)
                {
                    return;
                }
            }
            searchSpots.Add(spot);
        }

        /// <summary>Tests: search as if it had lost a doll at lastKnown heading that way (server).</summary>
        public void ServerSearchFrom(Vector3 lastKnown, Vector3 heading)
        {
            lastKnownLocation = lastKnown;
            lastKnownHeading = heading;
            BeginSearch(false);
        }

        /// <summary>Saw the chased doll climb into a wardrobe: go and open it.</summary>
        void BeginInspect(DMHidingSpot spot, DMDoll doll)
        {
            Debug.Log($"[DreamMovers] {name}: saw {doll.name} climb into {spot.name}, going to open it");
            inspecting = spot;
            inspectingFor = doll;
            searchSpots.Clear();
            searchIndex = 0;
            searchArrivedAt = 0f;
            chaseStallSince = 0f;
            SetState(DMMonsterState.Search);
            // Far enough back that the doors' exit spots (up to 1 m out) are free for whoever it pulls out, and out of
            // its own reach of them: pulled out, a doll gets a head start, not a grab.
            inspectFrom = ReachablePoint(spot.transform.TransformPoint(new Vector3(0f, 0f, spot.Size.z * 0.5f + 2.2f)));
            MoveTo(inspectFrom, chaseSpeed, true);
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
            spotProgress = 0f;
            target = null;
            StopInspecting();
            SetState(DMMonsterState.Patrol);
            if (afterHunt && menace > breatherAbove)
            {
                // Director: that was a lot. Back off for a while.
                breatherUntil = Time.time + breatherSeconds;
                Debug.Log($"[DreamMovers] {name}: pressure {menace:0.00} after the hunt, taking a {breatherSeconds:0} s breather away from the players");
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
            MoveTo(patrolPoints[patrolIndex], patrolSpeed);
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
            bool seek = !breather && quietSince > 0f && Time.time - quietSince > quietSeconds;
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
                Debug.Log($"[DreamMovers] {name}: quiet for {quietSeconds:0} s, heading toward the players");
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
                    DMDoll seen = FindVisibleDoll(out float distance, out float rate);
                    if (seen != null)
                    {
                        // Up close it notices about twice as fast; at the side of its eye or crouched at its feet, slower;
                        // on a breather, half as fast.
                        spotProgress += deltaTime * rate * (2f - Mathf.Min(distance, sightRange) / sightRange) * (OnBreather ? 0.5f : 1f)
                            * (seen.Equipment != null ? seen.Equipment.SpotScale : 1f);
                        if (spotProgress >= spotSeconds)
                        {
                            target = seen;
                            lastKnownLocation = seen.transform.position;
                            lastSeenTime = now;
                            previousSeenAt = lastKnownLocation;
                            previousSeenTime = now;
                            lastKnownHeading = Vector3.zero;
                            StopInspecting();
                            SetState(DMMonsterState.Chase);
                            chaseStallSince = 0f;
                            RingBell();
                            MoveTo(ReachablePoint(seen.transform.position), chaseSpeed, true);
                            break;
                        }
                    }
                    else
                    {
                        spotProgress = Mathf.Max(0f, spotProgress - deltaTime * 0.5f);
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
                            transform.Rotate(0f, searchTurnSpeed * deltaTime, 0f, Space.World);
                        }
                        float lookFor = searchIndex == 0 ? searchSeconds : searchSecondsPerSpot;
                        if (searchArrivedAt > 0f && now - searchArrivedAt > lookFor)
                        {
                            searchIndex++;
                            searchArrivedAt = 0f;
                            if (searchIndex < searchSpots.Count)
                            {
                                MoveTo(searchSpots[searchIndex], patrolSpeed);
                            }
                            else
                            {
                                ResumePatrol();
                            }
                        }
                        // Spots that turn out to be out of reach: never wait on them forever.
                        else if (StateAge > maxSearchSeconds)
                        {
                            ResumePatrol();
                        }
                    }
                    else if (patrolPoints.Count > 1 && IsMoveDone())
                    {
                        if (pauseUntil == 0f)
                        {
                            pauseUntil = now + pausePerPoint;
                        }
                        else if (now >= pauseUntil)
                        {
                            pauseUntil = 0f;
                            patrolIndex = DirectedPatrolPoint((patrolIndex + 1) % patrolPoints.Count);
                            MoveTo(patrolPoints[patrolIndex], patrolSpeed);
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
                    if (chased.IsHiding && now - lastSeenTime < 1f && chased.HidingSpot != null)
                    {
                        // It watched them climb in: a wardrobe is no hiding place from someone who saw you get in.
                        BeginInspect(chased.HidingSpot, chased);
                        break;
                    }
                    bool sees = CanSee(chased);
                    if (sees)
                    {
                        lastSeenTime = now;
                        lastKnownLocation = chased.transform.position;
                        // Which way they are going (for where to search if they get away).
                        if (now - previousSeenTime > 0.25f)
                        {
                            Vector3 moved = lastKnownLocation - previousSeenAt;
                            moved.y = 0f;
                            lastKnownHeading = moved / Mathf.Max(0.01f, now - previousSeenTime);
                            previousSeenAt = lastKnownLocation;
                            previousSeenTime = now;
                        }
                    }
                    if (now - lastSeenTime > loseSightSeconds)
                    {
                        // Lost them: check where they were last seen, then give up.
                        BeginSearch(false);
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
                        Vector3 toward = (sees ? chased.transform.position : lastKnownLocation) - transform.position;
                        toward.y = 0f;
                        if (toward.sqrMagnitude > 0.0001f)
                        {
                            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toward), 270f * deltaTime);
                        }
                    }
                    chaseStallSince = stalled ? (chaseStallSince == 0f ? now : chaseStallSince) : 0f;
                    if (stalled && now - chaseStallSince > loseSightSeconds)
                    {
                        BeginSearch(true);
                        break;
                    }
                    if (now - lastRepathTime > 0.4f)
                    {
                        lastRepathTime = now;
                        // Toward where it can actually stand: next to them if they are in view, else the last place it saw them.
                        MoveTo(ReachablePoint(sees ? chased.transform.position : lastKnownLocation), chaseSpeed, true);
                    }
                    if (now - lastBellTime > bellInterval)
                    {
                        RingBell();
                    }
                    break;
                }

                default:
                    ResumePatrol();
                    break;
            }

            suspicion.Value = State == DMMonsterState.Chase || inspecting != null ? (byte)255 : (byte)(Mathf.Clamp01(spotProgress / spotSeconds) * 255f);
            Trace(now);
        }

        /// <summary>
        /// At a wardrobe it saw the chased doll climb into: walk up, stand facing the doors for Inspect Seconds, then
        /// open them. Whoever it came for is put out in front (spotted: the chase and the bell start again); if they
        /// already left, or the doors cannot open, it gives up.
        /// </summary>
        void InspectWardrobe(float deltaTime, float now)
        {
            if (inspecting == null || !inspecting.IsSpawned || StateAge > maxSearchSeconds)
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
            if (now - searchArrivedAt < inspectSeconds)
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
            lastKnownLocation = doll.transform.position;
            lastSeenTime = now;
            lastKnownHeading = Vector3.zero;
            previousSeenAt = lastKnownLocation;
            previousSeenTime = now;
            SetState(DMMonsterState.Chase);
            chaseStallSince = 0f;
            RingBell();
            MoveTo(ReachablePoint(lastKnownLocation), chaseSpeed, true);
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
            Debug.Log($"[ButlerTrace] t={now:0.00} state={State} age={StateAge:0.00} suspicion={suspicion.Value} spot={spotProgress:0.00} sees={(sees ? 1 : 0)} ({why}) " +
                $"since-seen={(lastSeenTime > 0f ? now - lastSeenTime : -1f):0.00} last-known={lastKnownLocation} doll={(doll != null ? doll.transform.position.ToString() : "none")} " +
                $"{DescribeMove()} pos={transform.position} speed={Velocity.magnitude:0.00} search={searchIndex}/{searchSpots.Count} inspect={(inspecting != null ? inspecting.name : "-")} menace={menace:0.00} breather={(OnBreather ? 1 : 0)} look={lookYaw.Value:0}");
        }
    }
}
