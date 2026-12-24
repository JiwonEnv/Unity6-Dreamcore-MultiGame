using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace DreamMovers
{
    /// <summary>
    /// Base for the living antiques. Brains run on the server only (a small state machine in ServerThink, moving with a
    /// NavMeshAgent over the runtime navmesh); clients see the synced transform and state. Touching a doll downs it.
    /// Pivot at the feet. Ported from the UE5 ADMMonster.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public abstract class DMMonster : NetworkBehaviour
    {
        public static readonly List<DMMonster> All = new List<DMMonster>();

        [Tooltip("이 몬스터의 모든 숫자. 변형을 만들려면 에셋과 프리팹을 복제한다.")]
        [SerializeField] DMMonsterProfile profile;

        readonly NetworkVariable<DMMonsterState> monsterState = new NetworkVariable<DMMonsterState>(DMMonsterState.Idle);
        /// <summary>
        /// Whose doll it is reaching for right now (the moment before a grab), or <see cref="NobodyReached"/>: synced so
        /// that player gets the warning on screen.
        /// </summary>
        readonly NetworkVariable<ulong> reachingFor = new NetworkVariable<ulong>(NobodyReached);
        const ulong NobodyReached = ulong.MaxValue;
        /// <summary>A reach is under way. A flag, not the doll: a doll downed by another monster is destroyed, and
        /// Unity's null check would then make the reach look over without it ever being cleaned up.</summary>
        bool reachActive;
        DMDoll reachTarget;
        float reachStartedAt;
        int lastCatchFrame = -1;
        readonly List<Vector3> exposed = new List<Vector3>();

        protected NavMeshAgent agent;
        /// <summary>The parts of the navmesh it may walk on.</summary>
        internal int AreaMask => agent.areaMask;
        /// <summary>Null when its profile gives it no eyes.</summary>
        protected DMSightSense sight;
        /// <summary>Null when its profile gives it no ears.</summary>
        protected DMHearingSense hearing;
        /// <summary>What it remembers of every doll; null when its profile gives it no awareness.</summary>
        public DMPerception Perception { get; private set; }
        /// <summary>Null when it cannot be hurt.</summary>
        public DMMonsterHealth Health { get; private set; }
        /// <summary>Holds every visible part.</summary>
        public Transform BodyRoot { get; private set; }
        /// <summary>Server: held still because it reels or is gone (<see cref="DMMonsterHealth.IsHelpless"/>).</summary>
        bool heldStill;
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
        public bool IsReaching => reachingFor.Value != NobodyReached;

        /// <summary>Reaching for this player's doll.</summary>
        public bool IsReachingFor(ulong clientId) => reachingFor.Value == clientId;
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

            BodyRoot = new GameObject("Body").transform;
            BodyRoot.SetParent(transform, false);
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
            SlideAway();
            if (!IsSpawned || !IsServer || ThinkPaused || !agent.enabled || !agent.isOnNavMesh)
            {
                if (IsSpawned && IsServer)
                {
                    StopReaching();
                }
                return;
            }
            if (!RoundIsOn)
            {
                if (agent.hasPath)
                {
                    agent.ResetPath();
                }
                StopReaching();
                return;
            }
            if (IsHelpless != heldStill)
            {
                HoldStill(!heldStill);
            }
            if (heldStill)
            {
                return;
            }
            ServerThink(Time.deltaTime);
            // A reach only lasts while the brain keeps checking it (a state that does not grab, like standing idle,
            // drops it): otherwise it could be left planted, or grab later with no fresh reach.
            if (reachActive && lastCatchFrame != Time.frameCount)
            {
                StopReaching();
            }
        }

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

        void HoldStill(bool hold)
        {
            heldStill = hold;
            // First: ending a reach lets it walk again.
            StopReaching();
            agent.isStopped = hold;
            if (hold)
            {
                agent.velocity = Vector3.zero;
            }
        }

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
            StopReaching();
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
        protected void MoveTo(Vector3 goal, float speed, bool rightUpTo = false)
        {
            agent.speed = speed;
            agent.stoppingDistance = rightUpTo ? 0.1f : 0.4f;
            lastMoveGoal = goal;
            lastMoveAccepted = agent.SetDestination(goal);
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

        /// <summary>
        /// Close enough (Catch Radius beyond both capsules, similar height) and nothing static in between: a line from
        /// the top of the monster to the doll must not cross a wall, a tabletop or a wardrobe. Carried antiques and
        /// other characters do not shield anyone.
        /// </summary>
        public bool CanCatch(DMDoll doll)
        {
            if (doll == null || doll.IsDowned || doll.IsHiding || DMSafeZone.Contains(doll.Center))
            {
                return false;
            }
            Vector3 delta = doll.transform.position - transform.position;
            float reach = Radius + DMDoll.Radius + profile.catchRadius;
            if (new Vector2(delta.x, delta.z).sqrMagnitude > reach * reach || Mathf.Abs(delta.y) >= 1.5f)
            {
                return false;
            }
            // Reaching down from above: a wall or the top of a desk the doll crawled under is in the way.
            Vector3 from = transform.position + Vector3.up * (Height * 0.95f);
            doll.GetExposedPoints(exposed, false);
            // The middle of the body, or any part sticking out from under cover.
            exposed.Insert(0, doll.Center);
            foreach (Vector3 point in exposed)
            {
                if (!DMPhysics.StaticLinecast(from, point, transform, doll.transform))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Grabs in two steps: reaching for the first doll Can Catch allows, then, Catch Windup seconds later, downing
        /// it only if it is still in reach. A player's doll is seen by the server a moment late (0.3 to 0.7 m on a
        /// remote player), so an instant grab could land on someone who had already stepped away on their own screen;
        /// the reach gives them that moment back and shows the grab coming. Returns the doll downed, if any.
        /// </summary>
        protected DMDoll TryCatch()
        {
            lastCatchFrame = Time.frameCount;
            if (reachActive)
            {
                DMDoll doll = reachTarget;
                if (doll == null || !doll.IsSpawned)
                {
                    // Downed by another monster, or the player left: the reach is over.
                    StopReaching();
                }
                else if (Time.time - reachStartedAt < profile.catchWindup)
                {
                    // Planted, turning to the doll, arms out: the moment to get away.
                    Vector3 toward = doll.transform.position - transform.position;
                    toward.y = 0f;
                    if (toward.sqrMagnitude > 0.0001f)
                    {
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toward), 360f * Time.deltaTime);
                    }
                    return null;
                }
                else
                {
                    StopReaching();
                    if (CanCatch(doll))
                    {
                        doll.Down();
                        return doll;
                    }
                    // Got away: the next frame looks again.
                    return null;
                }
            }
            for (int i = DMDoll.All.Count - 1; i >= 0; --i)
            {
                DMDoll doll = DMDoll.All[i];
                if (CanCatch(doll))
                {
                    reachActive = true;
                    reachTarget = doll;
                    reachStartedAt = Time.time;
                    reachingFor.Value = doll.OwnerClientId;
                    // It stops dead to reach: walking (or sliding) on would carry it past the doll, and standing still
                    // is what lets a doll that moves away in time get away.
                    if (agent.enabled && agent.isOnNavMesh)
                    {
                        agent.isStopped = true;
                        agent.velocity = Vector3.zero;
                    }
                    break;
                }
            }
            return null;
        }

        /// <summary>Ends a reach (if any): free to move again, nobody warned any more.</summary>
        protected void StopReaching()
        {
            if (reachActive && agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = false;
            }
            reachActive = false;
            reachTarget = null;
            if (IsServer && reachingFor.Value != NobodyReached)
            {
                reachingFor.Value = NobodyReached;
            }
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
            // A reach started somewhere else does not carry over.
            StopReaching();
            OnServerPlaced();
        }

        /// <summary>After <see cref="ServerPlace"/>: drop anything tied to where it was (server).</summary>
        protected virtual void OnServerPlaced() { }

        /// <summary>Tests: freeze or wake the brain (server).</summary>
        public bool ThinkPaused { get; set; }
    }
}
