using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace DreamMovers
{
    /// <summary>
    /// Base for the living antiques. Brains run on the server only (a small state machine in ServerThink, moving with a
    /// NavMeshAgent over the runtime navmesh); clients see the synced transform and state. What it can do to a doll (catch it, charge at it, call others) are parts
    /// (<see cref="DMMonsterAbility"/>) its brain says when to use.
    /// Pivot at the feet. Ported from the UE5 ADMMonster.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public abstract class DMMonster : NetworkBehaviour
    {
        public static readonly List<DMMonster> All = new List<DMMonster>();

        [Tooltip("이 몬스터의 모든 숫자. 변형을 만들려면 에셋과 프리팹을 복제한다.")]
        [SerializeField] DMMonsterProfile profile;

        readonly NetworkVariable<DMMonsterState> monsterState = new NetworkVariable<DMMonsterState>(DMMonsterState.Idle);
        protected NavMeshAgent agent;
        /// <summary>The parts of the navmesh it may walk on.</summary>
        internal int AreaMask => agent.areaMask;
        /// <summary>Null when its profile gives it no eyes.</summary>
        protected DMSightSense sight;
        /// <summary>Its eyes; null for a blind one.</summary>
        internal DMSightSense Sight => sight;
        /// <summary>Null when its profile gives it no ears.</summary>
        protected DMHearingSense hearing;
        /// <summary>What it remembers of every doll; null when its profile gives it no awareness.</summary>
        public DMPerception Perception { get; private set; }
        /// <summary>Null when it cannot be hurt.</summary>
        public DMMonsterHealth Health { get; private set; }
        /// <summary>Everything it can do; empty for one that does nothing.</summary>
        public IReadOnlyList<DMMonsterAbility> Abilities => abilities;
        DMMonsterAbility[] abilities = Array.Empty<DMMonsterAbility>();
        /// <summary>Null when it cannot catch anyone.</summary>
        public DMCatchAbility Catch { get; private set; }
        /// <summary>Holds every visible part.</summary>
        public Transform BodyRoot { get; private set; }
        /// <summary>Around the body: its abilities move it as a whole (<see cref="DMMonsterPose"/>).</summary>
        public Transform PoseRoot { get; private set; }
        /// <summary>Between the two: its walk and breath move it (<see cref="DMMonsterGait"/>).</summary>
        public Transform GaitRoot { get; private set; }
        /// <summary>The legs of its placeholder body; none for one that has its own walk.</summary>
        public IReadOnlyList<DMLeg> Legs => legs;
        readonly List<DMLeg> legs = new List<DMLeg>();
        Vector3 spawnedAt;
        float spawnedYaw;
        float stateStartTime;
        Vector3 lastMoveGoal;
        bool lastMoveAccepted;
        /// <summary>Server: how far a blow still pushes it.</summary>
        Vector3 shove;

        public DMMonsterProfile Profile => profile;
        public DMMonsterState State => monsterState.Value;
        /// <summary>Reaching for a doll (about to grab): the players' cue to get away.</summary>
        public bool IsReaching => Catch != null && Catch.IsReaching;

        /// <summary>Reaching for this player's doll.</summary>
        public bool IsReachingFor(ulong clientId) => Catch != null && Catch.IsReachingFor(clientId);
        /// <summary>It notices bit by bit, and what it thinks may show over its head. Else it hears or it does not.</summary>
        public virtual bool ShowsItsMind => false;
        /// <summary>How much of somebody it has noticed (0..1), whoever it is.</summary>
        public virtual float Suspicion => 0f;
        /// <summary>It can be heard moving about from far off (its bells), so the screen says so, too.</summary>
        public virtual bool Jingles => false;
        /// <summary>Server: it leaves the dolls alone for a while.</summary>
        public virtual bool IsResting => false;
        /// <summary>0..1, how close it is to having noticed this player; everyone's own (synced). Blind ones: nothing.</summary>
        public virtual float NoticeOf(ulong clientId) => 0f;
        public abstract string DisplayName { get; }
        /// <summary>Capsule radius and height (m); the collider and the agent use them.</summary>
        public abstract float Radius { get; }
        public abstract float Height { get; }
        /// <summary>How far its body reaches ahead of and behind the capsule's middle (m), for one longer than it is wide; weapons aim at it.</summary>
        public virtual float HalfLength => 0f;
        public Vector3 Velocity => agent != null && agent.enabled ? agent.velocity : Vector3.zero;
        /// <summary>Flat direction it looks; a monster that turns its head says so here.</summary>
        public virtual Vector3 LookDirection => transform.forward;
        public float StateAge => Time.time - stateStartTime;

        /// <summary>Builds the placeholder body from parts. Called from Awake on every machine.</summary>
        protected abstract void BuildBody();

        protected virtual void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            Health = GetComponent<DMMonsterHealth>();
            abilities = GetComponents<DMMonsterAbility>();
            Catch = GetComponent<DMCatchAbility>();
            agent.radius = Radius;
            agent.height = Height;
            agent.angularSpeed = 300f;
            agent.acceleration = 30f;
            agent.autoBraking = true;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            // Safe zones are not for monsters: their paths end at the door.
            agent.areaMask = DMSafeZone.MonsterAreaMask;
            agent.enabled = false;

            var capsule = gameObject.AddComponent<CapsuleCollider>();
            capsule.radius = Radius;
            capsule.height = Height;
            capsule.center = new Vector3(0f, Height * 0.5f, 0f);
            // Kinematic: it shoves antiques out of the way but nothing pushes it.
            var body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;

            PoseRoot = new GameObject("Pose").transform;
            PoseRoot.SetParent(transform, false);
            GaitRoot = new GameObject("Gait").transform;
            GaitRoot.SetParent(PoseRoot, false);
            BodyRoot = new GameObject("Body").transform;
            BodyRoot.SetParent(GaitRoot, false);
            BuildBody();

            Perception = profile.awareness != null ? new DMPerception(profile.awareness) : null;
            if (profile.sight != null)
            {
                sight = gameObject.AddComponent<DMSightSense>();
                sight.Settings = profile.sight;
            }
            if (profile.hearing != null)
            {
                hearing = gameObject.AddComponent<DMHearingSense>();
                hearing.Settings = profile.hearing;
                hearing.AreaMask = agent.areaMask;
                hearing.Listens = () => IsSpawned && IsServer && !ThinkPaused && !IsHelpless && agent.isOnNavMesh && RoundIsOn;
                hearing.Heard += OnHeard;
            }
        }

        /// <summary>One of them is after someone, or thinks someone is there.</summary>
        internal static bool IsAnyoneHunting
        {
            get
            {
                foreach (DMMonster monster in All)
                {
                    if (monster.State != DMMonsterState.Idle && monster.State != DMMonsterState.Patrol && monster.State != DMMonsterState.Return)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        /// <summary>Not in the seconds of the summary (success, failure): then nobody is chased or caught.</summary>
        internal static bool RoundIsOn => DMGameState.Instance == null || DMGameState.Instance.RoundState == DMRoundState.Playing;

        /// <summary>Server: its ears caught something. Without hearing in the profile this never comes.</summary>
        protected virtual void OnHeard(DMHeardNoise noise) { }

        /// <summary>
        /// A placeholder part from UE5 numbers: location (cm) from the capsule center (X forward, Y right, Z up),
        /// scale of the 100 cm engine shape, rotation (pitch, yaw, roll degrees).
        /// </summary>
        protected internal MeshRenderer AddPart(string partName, DMShape shape, Vector3 ueLocation, Vector3 ueScale, Color color,
            float roughness = 0.6f, float metallic = 0f, Vector3 uePitchYawRoll = default)
        {
            float halfHeightCm = Height * 50f;
            Vector3 position = new Vector3(ueLocation.y, ueLocation.z + halfHeightCm, ueLocation.x) * 0.01f;
            Vector3 size = new Vector3(ueScale.y, ueScale.z, ueScale.x);
            // UE pitch tips the top forward when negative; Unity's X rotation tips it forward when positive.
            Vector3 euler = new Vector3(-uePitchYawRoll.x, uePitchYawRoll.y, -uePitchYawRoll.z);
            return DMShapes.AddPart(BodyRoot, partName, shape, position, size, color, roughness, metallic, euler);
        }

        /// <summary>Makes a part a leg: it swings from its top. beat: legs with the same one step together (0 or 1).</summary>
        protected internal void AddLeg(MeshRenderer part, int beat)
        {
            Transform leg = part.transform;
            Transform hip = new GameObject(part.name + "Hip").transform;
            hip.SetParent(BodyRoot, false);
            hip.localPosition = leg.localPosition + Vector3.up * (part.GetComponent<MeshFilter>().sharedMesh.bounds.extents.y * leg.localScale.y);
            leg.SetParent(hip, true);
            legs.Add(new DMLeg(hip, beat));
        }

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            monsterState.OnValueChanged += OnStateChanged;
            stateStartTime = Time.time;
            if (IsServer)
            {
                agent.enabled = true;
                PutOnNavMesh();
                spawnedAt = transform.position;
                spawnedYaw = transform.eulerAngles.y;
            }
            OnMonsterStateChanged();
        }

        public override void OnNetworkDespawn()
        {
            All.Remove(this);
            monsterState.OnValueChanged -= OnStateChanged;
        }

        void OnStateChanged(DMMonsterState previous, DMMonsterState current)
        {
            if (!IsServer)
            {
                OnMonsterStateChanged();
            }
        }

        void Update()
        {
            float deltaTime = Time.deltaTime;
            SlideAway();
            if (!IsSpawned || !IsServer || ThinkPaused || !agent.enabled || !agent.isOnNavMesh)
            {
                if (IsSpawned && IsServer)
                {
                    CancelAbilities();
                }
                return;
            }
            if (!RoundIsOn)
            {
                if (agent.hasPath)
                {
                    agent.ResetPath();
                }
                CancelAbilities();
                return;
            }
            if (IsHelpless)
            {
                StopAbilities();
                Plant(true);
                return;
            }
            ServerThink(deltaTime);
            bool planted = false;
            foreach (DMMonsterAbility ability in abilities)
            {
                ability.Think(deltaTime);
                planted |= ability.Plants;
            }
            // Planted dead on the spot: walking (or sliding) on in a warning would carry it past the doll, and standing
            // still is what lets a doll that moves away in time get away.
            Plant(planted);
        }

        void Plant(bool still)
        {
            if (agent.isStopped != still)
            {
                agent.isStopped = still;
            }
            if (still)
            {
                agent.velocity = Vector3.zero;
            }
        }

        void CancelAbilities()
        {
            foreach (DMMonsterAbility ability in abilities)
            {
                ability.Cancel();
            }
        }

        /// <summary>A blow: whatever it was about to do does not come.</summary>
        void StopAbilities()
        {
            foreach (DMMonsterAbility ability in abilities)
            {
                ability.Stop();
            }
        }

        /// <summary>Server: what gave this doll away, asked as it is caught. A monster with senses says which one here.</summary>
        protected internal virtual DMCaughtWhy WhyCaught(DMDoll doll) => DMCaughtWhy.TooClose;

        /// <summary>Server: it caught a doll.</summary>
        protected internal virtual void OnCaught() { }

        /// <summary>Server, from its health: a blow shoves it this far (m), quickly at first. It stays on the floor it may walk on.</summary>
        internal void ServerShove(Vector3 way) => shove = new Vector3(way.x, 0f, way.z);

        void SlideAway()
        {
            if (!IsSpawned || !IsServer || shove.sqrMagnitude < 0.0001f || !agent.enabled || !agent.isOnNavMesh)
            {
                shove = Vector3.zero;
                return;
            }
            const float PerSecond = 14f;
            Vector3 step = shove * (1f - Mathf.Exp(-PerSecond * Time.deltaTime));
            shove -= step;
            agent.Move(step);
        }

        /// <summary>Reeling, or driven off.</summary>
        bool IsHelpless => Health != null && Health.IsHelpless;

        /// <summary>Server, from its health: a blow landed (and it is steady again). It goes for where the blow came from.</summary>
        internal void ServerHurt(Vector3 from)
        {
            if (!ThinkPaused && RoundIsOn && agent.enabled && agent.isOnNavMesh)
            {
                OnHurt(from);
            }
        }

        /// <summary>Server: something there has woken it. Like a blow from there; not while it reels or is gone.</summary>
        public void ServerCall(Vector3 at)
        {
            if (!IsHelpless)
            {
                ServerHurt(at);
            }
        }

        /// <summary>Server: a blow came from there.</summary>
        protected virtual void OnHurt(Vector3 from) { }

        /// <summary>Server, from its health: driven off. It stops on the spot; what it was doing is over.</summary>
        internal void ServerGoAway()
        {
            CancelAbilities();
            StopMoving();
            SetState(DMMonsterState.Idle);
        }

        /// <summary>Server, from its health: back where it first stood.</summary>
        internal void ServerComeBack() => ServerPlace(spawnedAt, spawnedYaw);

        /// <summary>
        /// Server: stand the agent on the navmesh at its spawn point, or the nearest walkable spot. A monster that ends up
        /// off the mesh would stand still forever (it only thinks on the mesh), so say so loudly.
        /// </summary>
        void PutOnNavMesh()
        {
            if (agent.Warp(transform.position) && agent.isOnNavMesh)
            {
                return;
            }
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3f, agent.areaMask) && agent.Warp(hit.position))
            {
                Debug.LogWarning($"[DreamMovers] {name}: spawn point {transform.position} is off the navmesh, moved {Vector3.Distance(hit.position, transform.position):0.00} m to {hit.position}");
                return;
            }
            Debug.LogError($"[DreamMovers] {name}: no navmesh within 3 m of {transform.position}; it cannot move");
        }

        /// <summary>Server only, every frame.</summary>
        protected virtual void ServerThink(float deltaTime) { }

        /// <summary>Server and clients, whenever the state changes.</summary>
        protected virtual void OnMonsterStateChanged() { }

        protected internal void SetState(DMMonsterState state)
        {
            if (monsterState.Value == state)
            {
                return;
            }
            Debug.Log($"[DreamMovers] {name}: {monsterState.Value} -> {state}");
            monsterState.Value = state;
            stateStartTime = Time.time;
            OnMonsterStateChanged();
        }

        /// <summary>rightUpTo (chasing): all the way to the goal, not stopping short of it.</summary>
        protected internal void MoveTo(Vector3 goal, float speed, bool rightUpTo = false)
        {
            agent.speed = speed * DMStrength.Speed;
            agent.stoppingDistance = rightUpTo ? 0.1f : 0.4f;
            lastMoveGoal = goal;
            lastMoveAccepted = agent.SetDestination(goal);
        }

        /// <summary>Turns the whole body on the spot (degrees per second).</summary>
        protected internal void TurnToward(Vector3 point, float speed, float deltaTime)
        {
            Vector3 toward = point - transform.position;
            toward.y = 0f;
            if (toward.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toward), speed * deltaTime);
            }
        }

        protected internal void StopMoving()
        {
            if (agent.isOnNavMesh)
            {
                agent.ResetPath();
            }
        }

        /// <summary>True once the current move finished or failed.</summary>
        protected internal bool IsMoveDone()
        {
            if (!lastMoveAccepted || agent.pathPending)
            {
                return !lastMoveAccepted;
            }
            return !agent.hasPath || agent.pathStatus == NavMeshPathStatus.PathInvalid || agent.remainingDistance <= agent.stoppingDistance + 0.05f;
        }

        /// <summary>For logs: move status and goal.</summary>
        public string DescribeMove()
        {
            return $"move={(agent.pathPending ? "Pending" : agent.hasPath ? "Moving" : "Idle")} accepted={lastMoveAccepted} goal={lastMoveGoal} " +
                $"to-goal={Vector3.Distance(transform.position, lastMoveGoal):0.00} status={agent.pathStatus}";
        }

        /// <summary>Nearest point to location this monster may walk to, or location itself if none is close.</summary>
        protected internal Vector3 ReachablePoint(Vector3 location)
        {
            return NavMesh.SamplePosition(location, out NavMeshHit hit, 2.5f, agent.areaMask) ? hit.position : location;
        }

        /// <summary>Tests: move the monster without walking (server).</summary>
        public void ServerPlace(Vector3 position, float yaw)
        {
            // Off the navmesh (outside the house) the agent refuses; the transform still moves for geometry checks.
            if (!agent.Warp(position))
            {
                transform.position = position;
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Physics.SyncTransforms();
            // What it began somewhere else does not carry over.
            CancelAbilities();
            OnServerPlaced();
        }

        /// <summary>After <see cref="ServerPlace"/>: drop anything tied to where it was (server).</summary>
        protected virtual void OnServerPlaced() { }

        /// <summary>Tests: freeze or wake the brain (server).</summary>
        public bool ThinkPaused { get; set; }
    }
}
