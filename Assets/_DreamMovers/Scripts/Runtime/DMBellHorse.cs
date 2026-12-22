using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Bell Horse: blind, hunts by sound. It stands at its post until a noise reaches it (a bumped antique, sprinting,
    /// the butler's bell, wardrobe doors), then charges to where the sound came from, faster than a sprinting doll.
    /// There it searches for a few seconds and walks back. A doll that keeps still is safe even right beside it.
    /// Its own bells jingle while it runs, which is the players' warning (shown on the HUD until there is audio).
    /// Hearing, as blind hunters in other games do it (Lethal Company's eyeless dog and the like):
    /// - walls muffle: a sound with something solid in between is heard as if farther away (the butler's bell excepted:
    ///   it is meant to call the horse from far off);
    /// - faint sounds (landings, light bumps) only turn its head; a second one soon after, or any loud one (sprinting,
    ///   wardrobe doors, hard bumps, breaking), sends it;
    /// - it only roughly knows where a sound came from, so it can miss by a little;
    /// - before charging it rears up for a moment with its bells clanging, which is the warning to get out of the way.
    /// Ported from the UE5 ADMBellHorse (meters, m/s).
    /// </summary>
    public class DMBellHorse : DMMonster
    {
        static readonly Color Patina = new Color(0.22f, 0.42f, 0.36f);
        static readonly Color Bronze = new Color(0.45f, 0.3f, 0.16f);
        static readonly Color BellBrass = new Color(0.85f, 0.62f, 0.26f);

        [SerializeField] float chargeSpeed = 6f;
        [SerializeField] float returnSpeed = 1.7f;
        [SerializeField] float searchSeconds = 3f;
        [Tooltip("Things clattering closer than this (m) are ignored, so it does not chase what it knocks over itself. A doll's own steps always count.")]
        [SerializeField] float ignoreNoiseWithin = 2.5f;
        [Tooltip("A noise this loud (its reach, m) or louder sends it charging; fainter ones only turn its head.")]
        [SerializeField] float loudRadius = 7.5f;
        [Tooltip("Two faint noises within this many seconds send it charging.")]
        [SerializeField] float faintMemorySeconds = 4f;
        [Tooltip("How long it stands turned toward a faint noise before going back to its post.")]
        [SerializeField] float alertSeconds = 2.5f;
        [Tooltip("Something solid between the noise and the horse makes it sound this much farther away.")]
        [SerializeField] float wallMuffle = 1.6f;
        [Tooltip("How far off it may aim, as a share of the distance the noise came from (at most Max Aim Error).")]
        [SerializeField] float aimErrorShare = 0.12f;
        [SerializeField] float maxAimError = 2f;
        [Tooltip("Seconds it rears and clangs before running: the warning to get out of the way.")]
        [SerializeField] float chargeWindup = 0.6f;

        Vector3 post;
        Vector3 noiseLocation;
        UnityEngine.AI.NavMeshPath path;
        float lastFaintNoiseTime = -100f;
        /// <summary>Charging, but still rearing up until this time (then it runs).</summary>
        float runAt;
        bool running;

        public override string DisplayName => "종 달린 말";
        public override float Radius => 0.5f;
        public override float Height => 1.6f;
        public Vector3 Post => post;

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
                DMNoise.Heard += OnNoise;
            }
        }

        public override void OnNetworkDespawn()
        {
            DMNoise.Heard -= OnNoise;
            base.OnNetworkDespawn();
        }

        void OnNoise(Vector3 location, float radius, GameObject source)
        {
            // A sound from a safe zone leads nowhere it may go.
            if (ThinkPaused || source == gameObject || !agent.isOnNavMesh || !RoundIsOn || DMSafeZone.Contains(location))
            {
                return;
            }
            float distance = Vector3.Distance(location, transform.position);
            // A doll's footsteps and landings count however close: walking right past it is the last thing to get away with.
            bool fromDoll = source != null && source.GetComponent<DMDoll>() != null;
            if ((distance < ignoreNoiseWithin && !fromDoll) || distance > radius)
            {
                // Too close (its own clatter) or too far even in the open.
                return;
            }
            // The butler's bell is the call it waits for: heard through anything. Other sounds are muffled by walls.
            bool bell = source != null && source.GetComponent<DMButler>() != null;
            float heard = bell ? distance : HeardDistance(location, distance, radius, source);
            if (heard > radius)
            {
                return;
            }
            bool loud = bell || radius >= loudRadius || Time.time - lastFaintNoiseTime <= faintMemorySeconds;
            // Sounds come from wherever things hit (next to a wall, under furniture): head for the nearest walkable spot,
            // or the move fails and the horse never comes. It only roughly knows where, though.
            Vector3 aimed = location + Jitter(Mathf.Min(maxAimError, heard * aimErrorShare));
            if (!loud)
            {
                lastFaintNoiseTime = Time.time;
                if (State == DMMonsterState.Idle || State == DMMonsterState.Return || State == DMMonsterState.Alert)
                {
                    noiseLocation = aimed;
                    StopMoving();
                    SetState(DMMonsterState.Alert);
                }
                return;
            }
            lastFaintNoiseTime = -100f;
            noiseLocation = ReachablePoint(aimed);
            if (State == DMMonsterState.Charge && running)
            {
                // Already running: just turn toward the newer sound.
                MoveTo(noiseLocation, chargeSpeed);
                return;
            }
            if (State != DMMonsterState.Charge)
            {
                // Rear up first: bells clanging, then run.
                StopMoving();
                SetState(DMMonsterState.Charge);
                runAt = Time.time + chargeWindup;
                running = false;
            }
        }

        static bool RoundIsOn => DMGameState.Instance == null || DMGameState.Instance.RoundState == DMRoundState.Playing;

        /// <summary>
        /// How far away a sound seems: straight-line distance in the open; with something solid in between, the walk
        /// around it (through doorways) or the straight distance times Wall Muffle, whichever is longer.
        /// </summary>
        float HeardDistance(Vector3 location, float straight, float radius, GameObject source)
        {
            Vector3 ear = transform.position + Vector3.up * (Height * 0.8f);
            // Up to just short of the sound: a door creak comes from inside the wardrobe and a bump from the surface it
            // hit, and neither the source itself nor that surface counts as a wall in between.
            Vector3 from = location + Vector3.up * 0.1f;
            Vector3 toEar = ear - from;
            Vector3 end = from + toEar.normalized * Mathf.Min(0.3f, toEar.magnitude * 0.5f);
            if (!DMPhysics.StaticLinecast(ear, end, transform, source != null ? source.transform : null))
            {
                return straight;
            }
            float muffled = straight * wallMuffle;
            if (muffled > radius)
            {
                // Already out of earshot through the wall: no need to work out the walk around.
                return muffled;
            }
            path ??= new UnityEngine.AI.NavMeshPath();
            if (UnityEngine.AI.NavMesh.CalculatePath(transform.position, ReachablePoint(location), agent.areaMask, path)
                && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete)
            {
                float walk = 0f;
                for (int i = 1; i < path.corners.Length; i++)
                {
                    walk += Vector3.Distance(path.corners[i - 1], path.corners[i]);
                }
                return Mathf.Max(walk, muffled);
            }
            return muffled;
        }

        static Vector3 Jitter(float amount)
        {
            Vector2 offset = Random.insideUnitCircle * amount;
            return new Vector3(offset.x, 0f, offset.y);
        }

        void TurnToward(Vector3 point, float deltaTime)
        {
            Vector3 toward = point - transform.position;
            toward.y = 0f;
            if (toward.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toward), 240f * deltaTime);
            }
        }

        /// <summary>Charging but still rearing up (the warning before it runs).</summary>
        public bool IsRearing => State == DMMonsterState.Charge && !running;

        /// <summary>Tests: send it home and stop it, so a noisy check does not leave it in the way.</summary>
        public void ServerPark()
        {
            ServerPlace(post, transform.eulerAngles.y);
            StopMoving();
            running = false;
            lastFaintNoiseTime = -100f;
            SetState(DMMonsterState.Idle);
        }

        protected override void ServerThink(float deltaTime)
        {
            switch (State)
            {
                case DMMonsterState.Alert:
                    // Head turned toward the faint sound, listening; nothing more: back to its post.
                    TryCatch();
                    TurnToward(noiseLocation, deltaTime);
                    if (StateAge > alertSeconds)
                    {
                        SetState(DMMonsterState.Return);
                        MoveTo(post, returnSpeed);
                    }
                    break;

                case DMMonsterState.Charge:
                    TryCatch();
                    if (!running)
                    {
                        TurnToward(noiseLocation, deltaTime);
                        if (Time.time >= runAt)
                        {
                            running = true;
                            MoveTo(noiseLocation, chargeSpeed);
                        }
                        break;
                    }
                    if (IsMoveDone())
                    {
                        StopMoving();
                        running = false;
                        SetState(DMMonsterState.Search);
                    }
                    break;

                case DMMonsterState.Search:
                    // Standing where the sound was; anyone who bumps into it now is caught.
                    TryCatch();
                    transform.Rotate(0f, 60f * deltaTime, 0f, Space.World);
                    if (StateAge > searchSeconds)
                    {
                        SetState(DMMonsterState.Return);
                        MoveTo(post, returnSpeed);
                    }
                    break;

                case DMMonsterState.Return:
                    TryCatch();
                    if (IsMoveDone())
                    {
                        SetState(DMMonsterState.Idle);
                    }
                    break;
            }
        }
    }
}
