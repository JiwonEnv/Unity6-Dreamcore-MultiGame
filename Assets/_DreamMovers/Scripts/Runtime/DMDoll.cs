using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace DreamMovers
{
    /// <summary>
    /// First-person doll, one per player. Small capsule (the dolls are about 2.5 heads tall), a placeholder body that
    /// only other players see, and the thread grab (<see cref="DMGrab"/>). Hold Ctrl to crouch (60 cm, slow, silent),
    /// Shift to sprint (loud), E to climb into a wardrobe. Input comes from the shared, rebindable DMControls.
    /// Movement is owner-driven (the owner's NetworkTransform pushes position and yaw); the server reads the synced
    /// state for noise, sight and catching. Ported from the UE5 ADMCharacter. Pivot at the feet.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class DMDoll : NetworkBehaviour
    {
        public const float Radius = 0.28f;
        public const float StandingHeight = 1.1f;
        /// <summary>Low enough to hide under a 70 cm tabletop.</summary>
        public const float CrouchedHeight = 0.6f;
        const float StandingEye = 0.9f;
        const float CrouchedEye = 0.5f;

        /// <summary>Every spawned doll on this machine.</summary>
        public static readonly List<DMDoll> All = new List<DMDoll>();

        /// <summary>This machine's own doll, if it has one.</summary>
        public static DMDoll Local { get; private set; }

        [Header("Movement (m, m/s)")]
        [SerializeField] float walkSpeed = 3.3f;
        [SerializeField] float sprintSpeed = 5.2f;
        [Tooltip("Crouched dolls make no footstep noise at this speed.")]
        [SerializeField] float crouchSpeed = 1.5f;
        [SerializeField] float jumpSpeed = 3.8f;
        [SerializeField, Range(0f, 1f)] float airControl = 0.35f;
        [Tooltip("Degrees per pixel of mouse movement.")]
        [SerializeField] float lookSensitivity = 0.1f;

        [Header("Noise (m)")]
        [Tooltip("Sprinting footsteps are heard this far.")]
        [SerializeField] float sprintNoiseRadius = 8f;
        [Tooltip("Walking footsteps are heard this far (a faint sound: the horse turns, and charges if they keep coming). Crouched dolls are silent.")]
        [SerializeField] float walkNoiseRadius = 4f;
        [SerializeField] float landingNoiseRadius = 5f;

        // Owner-written view state the server aims the grab from.
        readonly NetworkVariable<float> pitch = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<bool> crouched = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<bool> grounded = new NetworkVariable<bool>(true, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<NetworkObjectReference> hidingSpot = new NetworkVariable<NetworkObjectReference>();

        CharacterController controller;
        NetworkTransform networkTransform;
        DMGrab grab;
        Transform body;
        MeshRenderer bodyRenderer;
        MeshRenderer headRenderer;
        /// <summary>The ears, collar and hat this doll wears.</summary>
        readonly List<Renderer> lookParts = new List<Renderer>();
        /// <summary>What was last put on, none yet at first.</summary>
        DMLook? dressedAs;
        Vector3 velocity;
        bool downed;

        // Owner input.
        /// <summary>This doll reads the shared controls (<see cref="DMControls"/>), so key changes apply at once.</summary>
        bool readsControls;
        /// <summary>Input reached the doll last frame; when a menu or alt-tab cuts it off, held buttons are let go once.</summary>
        bool inputWasLive;

        // Server bookkeeping.
        Vector3 lastServerPosition;
        float serverSpeed;
        float footstepTimer;
        /// <summary>Owner: when the controller last stood on something (brief step-down gaps are not a fall).</summary>
        float lastOnGroundTime;
        /// <summary>A gap shorter than this between floor contacts (stairs, slopes) is not a jump or a fall.</summary>
        const float AirborneAfterSeconds = 0.15f;
        /// <summary>The server sees a jump this big in one frame only from a teleport (wardrobe exit, respawn), not from running.</summary>
        const float TeleportJumpMeters = 1.5f;

        /// <summary>Tests drive the doll through this instead of the devices when it is set (owner only).</summary>
        public DMDollInput? ScriptedInput { get; set; }

        public DMGrab Grab => grab;
        /// <summary>What it took along, or null on a doll without that part.</summary>
        public DMDollEquipment Equipment { get; private set; }

        IDMExposure[] exposures;

        /// <summary>Server: how fast eyes notice it, everything about it together (1: plain).</summary>
        public float SpotScale
        {
            get
            {
                float scale = 1f;
                foreach (IDMExposure exposure in exposures)
                {
                    scale *= exposure.SpotScale;
                }
                return scale;
            }
        }

        /// <summary>Server: how far its footsteps are heard, everything about it together (1: plain).</summary>
        public float FootstepScale
        {
            get
            {
                float scale = 1f;
                foreach (IDMExposure exposure in exposures)
                {
                    scale *= exposure.FootstepScale;
                }
                return scale;
            }
        }
        public float Pitch => pitch.Value;
        public float Yaw => transform.eulerAngles.y;
        public bool IsCrouched => crouched.Value;
        public bool IsDowned => downed;
        public bool IsHiding => HidingSpot != null;
        public bool IsGrounded => grounded.Value;
        public float Height => crouched.Value ? CrouchedHeight : StandingHeight;
        /// <summary>Horizontal speed the server measured from the synced position (m/s).</summary>
        public float ServerSpeed => serverSpeed;

        public DMHidingSpot HidingSpot => hidingSpot.Value.TryGet(out NetworkObject spot) ? spot.GetComponent<DMHidingSpot>() : null;

        /// <summary>The eyes: the server aims the grab and monsters look from or at here.</summary>
        public Vector3 EyePosition => transform.position + Vector3.up * (crouched.Value ? CrouchedEye : StandingEye);

        public Vector3 Center => transform.position + Vector3.up * (Height * 0.5f);

        public Quaternion ViewRotation => Quaternion.Euler(pitch.Value, transform.eulerAngles.y, 0f);

        public static DMDoll ForClient(ulong clientId)
        {
            foreach (DMDoll doll in All)
            {
                if (doll.OwnerClientId == clientId && !doll.downed)
                {
                    return doll;
                }
            }
            return null;
        }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            networkTransform = GetComponent<NetworkTransform>();
            grab = GetComponent<DMGrab>();
            Equipment = GetComponent<DMDollEquipment>();
            exposures = GetComponents<IDMExposure>();
            controller.radius = Radius;
            controller.stepOffset = 0.3f;
            controller.skinWidth = 0.02f;
            // A slow crouch at a high frame rate moves less than the default 1 mm per frame, which the controller drops.
            controller.minMoveDistance = 0f;
            FitController(false);

            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            bodyRenderer = DMShapes.AddPart(body, "Torso", DMShape.Cylinder, Vector3.zero, Vector3.one, Color.white);
            headRenderer = DMShapes.AddPart(body, "Head", DMShape.Sphere, Vector3.zero, Vector3.one, Color.white);
            FitBody(false);
        }

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            crouched.OnValueChanged += OnCrouchedChanged;
            hidingSpot.OnValueChanged += OnHidingChanged;
            grounded.OnValueChanged += OnGroundedChanged;
            dressedAs = null;
            UpdateLook();
            if (IsOwner)
            {
                Local = this;
                // Only other players see the body; its shadow stays.
                bodyRenderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                headRenderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                BuildInput();
            }
            lastServerPosition = transform.position;
            ApplyHiding();
        }

        public override void OnNetworkDespawn()
        {
            All.Remove(this);
            crouched.OnValueChanged -= OnCrouchedChanged;
            hidingSpot.OnValueChanged -= OnHidingChanged;
            grounded.OnValueChanged -= OnGroundedChanged;
            if (Local == this)
            {
                Local = null;
            }
            if (readsControls)
            {
                DMControls.Map.Disable();
                readsControls = false;
            }
            if (IsServer && HidingSpot != null)
            {
                HidingSpot.Release(this);
            }
        }

        void BuildInput()
        {
            DMControls.Map.Enable();
            readsControls = true;
        }

        void FitController(bool isCrouched)
        {
            float height = isCrouched ? CrouchedHeight : StandingHeight;
            controller.height = height;
            controller.center = new Vector3(0f, height * 0.5f, 0f);
        }

        /// <summary>Fits the placeholder body to the standing or crouched capsule (UE offsets, from the feet).</summary>
        void FitBody(bool isCrouched)
        {
            Transform torso = bodyRenderer.transform;
            Transform head = headRenderer.transform;
            torso.localPosition = new Vector3(0f, isCrouched ? 0.2f : 0.4f, 0f);
            torso.localScale = DMShapes.ScaleFor(DMShape.Cylinder, new Vector3(0.5f, isCrouched ? 0.4f : 0.8f, 0.5f));
            head.localPosition = new Vector3(0f, isCrouched ? 0.45f : 1f, 0f);
            head.localScale = Vector3.one * (isCrouched ? 0.4f : 0.45f);
        }

        void OnCrouchedChanged(bool previous, bool current)
        {
            FitBody(current);
            if (!IsOwner)
            {
                FitController(current);
            }
        }

        void OnGroundedChanged(bool previous, bool current)
        {
            if (IsServer && current && !previous && !IsHiding)
            {
                DMNoise.Report(transform.position, landingNoiseRadius, gameObject, DMNoiseKind.Landing);
            }
        }

        void OnHidingChanged(NetworkObjectReference previous, NetworkObjectReference current) => ApplyHiding();

        /// <summary>Hiding on whichever machine runs it: no collision, no movement, body hidden.</summary>
        void ApplyHiding()
        {
            bool hiding = IsHiding;
            controller.enabled = !hiding;
            body.gameObject.SetActive(!hiding);
            velocity = Vector3.zero;
        }

        // ---- Owner ----

        /// <summary>Wear what the owner picked (from the room's player list; the first of everything until it is there).</summary>
        void UpdateLook()
        {
            DMLook look = default;
            if (DMGameState.Instance != null && DMGameState.Instance.TryGetPlayer(OwnerClientId, out DMPlayerEntry entry))
            {
                look = entry.Look;
            }
            if (dressedAs.HasValue && dressedAs.Value.Equals(look))
            {
                return;
            }
            dressedAs = look;
            DMWardrobeData.Current.Dress(look, bodyRenderer, headRenderer, lookParts);
            if (IsOwner)
            {
                // Only other players see the body; its shadow stays. (The dressing room shows a figure of its own.)
                foreach (Renderer part in lookParts)
                {
                    part.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                }
            }
        }

        void Update()
        {
            if (!IsSpawned)
            {
                return;
            }
            UpdateLook();
            if (IsOwner)
            {
                OwnerUpdate();
            }
            if (IsServer)
            {
                ServerUpdate();
            }
        }

        DMDollInput ReadInput()
        {
            if (ScriptedInput.HasValue)
            {
                return ScriptedInput.Value;
            }
            if (!readsControls || !DMControls.Map.enabled || !Application.isFocused || Cursor.lockState != CursorLockMode.Locked)
            {
                // The release of a held grab never arrives once input stops (pause menu, alt-tab): let go here.
                bool cutOff = inputWasLive;
                inputWasLive = false;
                // Posture stays as it was (a menu must not stand the doll up and give it away).
                return new DMDollInput { GrabReleased = cutOff, Crouch = crouched.Value };
            }
            inputWasLive = true;
            return new DMDollInput
            {
                Move = DMControls.Move.ReadValue<Vector2>(),
                Look = LookDelta(),
                Jump = DMControls.Jump.WasPressedThisFrame(),
                Sprint = DMControls.Sprint.IsPressed(),
                Crouch = DMControls.Crouch.IsPressed(),
                GrabPressed = DMControls.Grab.WasPressedThisFrame(),
                GrabReleased = DMControls.Grab.WasReleasedThisFrame(),
                HoldDistance = DMControls.HoldDistance.ReadValue<float>(),
                Interact = DMControls.Interact.WasPressedThisFrame(),
                Rotate = DMControls.Rotate.IsPressed(),
                UseSlot = DMControls.UseFirst.WasPressedThisFrame() ? 1 : DMControls.UseSecond.WasPressedThisFrame() ? 2 : 0
            };
        }

        /// <summary>Mouse look scaled by the player's sensitivity, Y flipped if they asked.</summary>
        Vector2 LookDelta()
        {
            DMSettings settings = DMSettings.Current;
            Vector2 look = DMControls.Look.ReadValue<Vector2>() * (lookSensitivity * settings.mouseSensitivity);
            if (settings.invertY)
            {
                look.y = -look.y;
            }
            return look;
        }

        void OwnerUpdate()
        {
            if (Cursor.lockState != CursorLockMode.Locked && Application.isFocused && Mouse.current != null
                && Mouse.current.leftButton.wasPressedThisFrame && !DMOutGameUI.BlocksGameInput)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                return;
            }
            // Esc opens the pause menu (which frees the mouse); without one (tests, old scenes) it just frees the mouse.
            if (DMOutGameUI.Instance == null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            DMDollInput input = ReadInput();
            if (input.Rotate && grab.CanRotateHeld)
            {
                // The mouse turns the held item; the view stays on it.
                grab.RotateHeld(input.Look);
            }
            else
            {
                // Look works even while hiding (peeking through the gap).
                transform.Rotate(0f, input.Look.x, 0f, Space.World);
                pitch.Value = Mathf.Clamp(pitch.Value - input.Look.y, -85f, 85f);
            }

            if (input.GrabPressed && !IsHiding)
            {
                grab.TryGrab();
            }
            if (input.GrabReleased)
            {
                grab.Release();
            }
            if (Mathf.Abs(input.HoldDistance) > 0.01f)
            {
                grab.AdjustHoldDistance(input.HoldDistance);
            }
            if (input.UseSlot > 0 && Equipment != null)
            {
                Equipment.UseRpc((byte)(input.UseSlot - 1));
            }
            if (input.Interact && !DMOutGameUI.BlocksGameInput)
            {
                // In front of the waiting room's wardrobe the key changes clothes (this machine only); otherwise the
                // server decides (wardrobes in the dream, the host's "into the dream" in the waiting room).
                if (DMOutfitWardrobe.InReach(this) != null && DMMyLook.CanChange && DMOutGameUI.Instance != null)
                {
                    DMOutGameUI.Instance.OpenOutfit();
                }
                else if (DMInteractable.InReach(this) is DMInteractable usable)
                {
                    usable.Use();
                }
                else
                {
                    InteractRpc();
                }
            }

            // No floor yet (the client is still building the map) or inside a wardrobe: stay put.
            if (IsHiding || !DMLevelSync.Ready || !controller.enabled)
            {
                return;
            }

            // Crouch: hold to stay low; stays crouched on its own while something low is overhead.
            bool wantCrouch = input.Crouch;
            if (crouched.Value && !wantCrouch && !HasHeadroom())
            {
                wantCrouch = true;
            }
            if (wantCrouch != crouched.Value)
            {
                crouched.Value = wantCrouch;
                FitController(wantCrouch);
            }

            float speed = crouched.Value ? crouchSpeed : input.Sprint ? sprintSpeed : walkSpeed;
            Vector3 wish = transform.TransformDirection(new Vector3(input.Move.x, 0f, input.Move.y));
            wish = Vector3.ClampMagnitude(wish, 1f) * speed;
            bool onGround = controller.isGrounded;
            if (onGround)
            {
                velocity.x = wish.x;
                velocity.z = wish.z;
                velocity.y = -1f;
                if (input.Jump && !crouched.Value)
                {
                    velocity.y = jumpSpeed;
                }
            }
            else
            {
                // A little steering in the air.
                Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
                flat = Vector3.MoveTowards(flat, wish, speed * airControl * 4f * Time.deltaTime);
                velocity.x = flat.x;
                velocity.z = flat.z;
                velocity.y += Physics.gravity.y * Time.deltaTime;
            }
            controller.Move(velocity * Time.deltaTime);
            if (controller.isGrounded)
            {
                lastOnGroundTime = Time.time;
            }
            // isGrounded flickers on step-downs and slopes; a landing noise needs a real moment in the air.
            bool settledOnGround = controller.isGrounded || Time.time - lastOnGroundTime < AirborneAfterSeconds;
            if (grounded.Value != settledOnGround)
            {
                grounded.Value = settledOnGround;
            }
        }

        bool HasHeadroom()
        {
            Vector3 bottom = transform.position + Vector3.up * (Radius + 0.05f);
            Vector3 top = transform.position + Vector3.up * (StandingHeight - Radius);
            foreach (Collider hit in Physics.OverlapCapsule(bottom, top, Radius * 0.95f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (!hit.transform.IsChildOf(transform) && hit.attachedRigidbody == null)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>A standing doll has room here (feet position); things that can be pushed away do not count.</summary>
        public static bool FitsAt(Vector3 feet)
        {
            foreach (Collider hit in Physics.OverlapCapsule(feet + Vector3.up * (Radius + 0.05f), feet + Vector3.up * (StandingHeight - Radius), Radius * 0.95f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.attachedRigidbody == null)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>Owner: move without interpolation (wardrobes, tests).</summary>
        public void OwnerTeleport(Vector3 position, float yaw)
        {
            bool wasEnabled = controller.enabled;
            controller.enabled = false;
            networkTransform.Teleport(position, Quaternion.Euler(0f, yaw, 0f), transform.localScale);
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            Physics.SyncTransforms();
            controller.enabled = wasEnabled && !IsHiding;
            velocity = Vector3.zero;
        }

        /// <summary>Owner: set the view pitch directly (tests).</summary>
        public void OwnerSetPitch(float degrees) => pitch.Value = Mathf.Clamp(degrees, -85f, 85f);

        /// <summary>Owner: crouch or stand right away (tests).</summary>
        public void OwnerSetCrouched(bool value)
        {
            crouched.Value = value;
            FitController(value);
        }

        /// <summary>Server: move a doll whose owner may be remote (the owner moves it, the result syncs back).</summary>
        public void ServerTeleport(Vector3 position, float yaw) => TeleportOwnerRpc(position, yaw, false, false);

        /// <param name="intoHiding">
        /// Going into a wardrobe. The hiding flag (a network variable) can arrive a frame or two after this message,
        /// so the doll stops colliding and moving here already: placed inside the wardrobe with its controller still
        /// on, the next move would push it back out and it would end up "hidden" outside.
        /// </param>
        [Rpc(SendTo.Owner)]
        void TeleportOwnerRpc(Vector3 position, float yaw, bool stand, bool intoHiding)
        {
            if (stand && crouched.Value)
            {
                crouched.Value = false;
                FitController(false);
            }
            if (intoHiding)
            {
                controller.enabled = false;
                body.gameObject.SetActive(false);
                velocity = Vector3.zero;
            }
            OwnerTeleport(position, yaw);
        }

        /// <summary>Server: a line on this doll's owner's screen.</summary>
        public void ServerTellOwner(string text) => MessageOwnerRpc(text);

        [Rpc(SendTo.Owner)]
        void MessageOwnerRpc(string text)
        {
            DMHud.ShowMessage(text);
        }

        // ---- Server ----

        void ServerUpdate()
        {
            Vector3 position = transform.position;
            Vector3 delta = position - lastServerPosition;
            lastServerPosition = position;
            delta.y = 0f;
            if (delta.magnitude > TeleportJumpMeters)
            {
                // Teleported (out of a wardrobe, revived): not footsteps.
                serverSpeed = 0f;
                return;
            }
            float measured = Time.deltaTime > 0f ? delta.magnitude / Time.deltaTime : 0f;
            // Smoothed: owner updates arrive in steps, not every frame.
            serverSpeed = Mathf.Lerp(serverSpeed, measured, 1f - Mathf.Exp(-Time.deltaTime * 8f));
            bool onFeet = !crouched.Value && grounded.Value && !IsHiding;
            bool sprinting = onFeet && serverSpeed > walkSpeed + 0.3f;
            // Faster than a crouch: a crouched doll (1.5 m/s) never gets here, a walking one (3.3 m/s) does.
            bool walking = onFeet && serverSpeed > crouchSpeed + 0.5f;
            footstepTimer -= Time.deltaTime;
            if ((sprinting || walking) && footstepTimer <= 0f)
            {
                footstepTimer = sprinting ? 0.35f : 0.5f;
                DMNoise.Report(position, (sprinting ? sprintNoiseRadius : walkNoiseRadius) * FootstepScale, gameObject, DMNoiseKind.Footstep);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void InteractRpc()
        {
            ServerInteract();
        }

        /// <summary>
        /// Server: E pressed. Out of the wardrobe if inside, else into the closest reachable one (empty hands only).
        /// In the waiting room the host's press opens the workshop.
        /// </summary>
        public void ServerInteract()
        {
            if (downed)
            {
                return;
            }
            if (DMWaitingRoom.Instance != null)
            {
                // No hiding in the waiting room: here the key is the host's "to the workshop" (its clothes wardrobe is
                // handled on the player's own machine before anything is sent, see OwnerUpdate).
                if (IsOwnedByServer)
                {
                    DMWaitingRoom.Instance.TryStart();
                }
                return;
            }
            DMHidingSpot spot = HidingSpot;
            if (spot != null)
            {
                if (!spot.Leave(this))
                {
                    MessageOwnerRpc("서랍장 문이 무언가에 막혀 있다");
                }
                return;
            }
            // Climbing in with an antique on the thread is not allowed: let go first.
            if (grab.HeldValuable != null)
            {
                return;
            }
            DMHidingSpot reachable = DMHidingSpot.FindReachable(this);
            if (reachable != null)
            {
                reachable.TryEnter(this);
            }
        }

        /// <summary>Server, called by the wardrobe: the doll is inside, out of sight and out of reach.</summary>
        public void EnterHiding(DMHidingSpot spot, Vector3 location, float facingYaw)
        {
            if (!IsServer || spot == null)
            {
                return;
            }
            grab.ServerDropHeld();
            hidingSpot.Value = spot.NetworkObject;
            TeleportOwnerRpc(location, facingYaw, true, true);
        }

        public void LeaveHiding(Vector3 exitLocation)
        {
            if (!IsServer)
            {
                return;
            }
            // The wardrobe already checked that this spot is free and has floor under it.
            hidingSpot.Value = default;
            TeleportOwnerRpc(exitLocation, transform.eulerAngles.y, false, false);
        }

        /// <summary>Server: caught by a monster. The doll bursts into a cotton ball teammates can carry to the extraction zone.</summary>
        public void Down()
        {
            if (!IsServer || downed)
            {
                return;
            }
            downed = true;
            DMSounds.PlayForEveryone(DMSoundCue.Caught, Center);
            Debug.Log($"[DreamMovers] {name} (client {OwnerClientId}) was caught");
            DMHidingSpot spot = HidingSpot;
            if (spot != null)
            {
                spot.Release(this);
            }
            grab.ServerDropHeld();
            if (DMGameMode.Instance != null)
            {
                DMGameMode.Instance.SpawnCottonBall(OwnerClientId, Center, transform.eulerAngles.y);
            }
            NetworkObject.Despawn(true);
        }

        // Head, chest, four around the hips, two feet. x: right, y: share of the height, z: forward (both in radii).
        static readonly Vector3[] PartOffsets =
        {
            new Vector3(0f, 0.82f, 0f), new Vector3(0f, 0.62f, 0f),
            new Vector3(0f, 0.45f, 0.75f), new Vector3(0.75f, 0.45f, 0f), new Vector3(0f, 0.45f, -0.75f), new Vector3(-0.75f, 0.45f, 0f),
            new Vector3(0.45f, 0.12f, 0f), new Vector3(-0.45f, 0.12f, 0f),
        };
        static readonly float[] StandingWeights = { 0.2f, 0.24f, 0.1f, 0.1f, 0.1f, 0.1f, 0.08f, 0.08f };
        /// <summary>Crouched, the chest is what counts and a head peeking out over something hardly does: peeking is fair.</summary>
        static readonly float[] CrouchedWeights = { 0.06f, 0.34f, 0.11f, 0.11f, 0.11f, 0.11f, 0.08f, 0.08f };

        readonly DMBodyPoint[] bodyParts = new DMBodyPoint[PartOffsets.Length];
        int partsFrame = -1;
        Vector3 partsAt;
        float partsYaw;
        bool partsCrouched;

        /// <summary>
        /// Eight parts of the body for eyes to look for, worked out once a frame however many monsters look. A part with
        /// something static right above it is under cover: a doll fully under a desk shows nothing, even from far away
        /// where a line would pass below the tablecloth, and one sticking out shows what sticks out.
        /// </summary>
        public DMBodyPoint[] BodyParts()
        {
            Vector3 position = transform.position;
            float yaw = transform.eulerAngles.y;
            if (partsFrame == Time.frameCount && partsAt == position && partsYaw == yaw && partsCrouched == IsCrouched)
            {
                return bodyParts;
            }
            partsFrame = Time.frameCount;
            partsAt = position;
            partsYaw = yaw;
            partsCrouched = IsCrouched;
            Quaternion facing = Quaternion.Euler(0f, yaw, 0f);
            float[] weights = partsCrouched ? CrouchedWeights : StandingWeights;
            for (int i = 0; i < PartOffsets.Length; ++i)
            {
                Vector3 offset = PartOffsets[i];
                Vector3 point = position + facing * new Vector3(offset.x * Radius, offset.y * Height, offset.z * Radius);
                // From at least the middle up: a desk above the head is above the feet too.
                Vector3 above = point;
                above.y = Mathf.Max(point.y, position.y + Height * 0.5f) + 0.6f;
                bodyParts[i] = new DMBodyPoint(point, weights[i], !DMPhysics.StaticLinecast(point, above, transform));
            }
            return bodyParts;
        }

        /// <summary>
        /// Points a monster can grab: the eyes, plus every point around the body (at its middle) that has
        /// nothing static within 60 cm above it. A doll fully under a desk gives only its eyes; one sticking out past
        /// the edge also gives the part that sticks out.
        /// </summary>
        public void GetExposedPoints(List<Vector3> points, bool includeEyes = true)
        {
            points.Clear();
            // The eyes count only when nothing is above them, like the body points: a crouched doll fully under a desk
            // has its eyes below the tablecloth, which a candle far away would otherwise see under the hem.
            Vector3 eye = EyePosition;
            if (includeEyes && !DMPhysics.StaticLinecast(eye, eye + Vector3.up * 0.6f, transform))
            {
                points.Add(eye);
            }
            Vector3 center = Center;
            // Three quarters of the radius: a doll whose side pokes out a few centimeters still counts as under cover.
            float radius = Radius * 0.75f;
            for (int step = 0; step < 8; ++step)
            {
                Vector3 point = center + Quaternion.Euler(0f, step * 45f, 0f) * Vector3.forward * radius;
                if (!DMPhysics.StaticLinecast(point, point + Vector3.up * 0.6f, transform))
                {
                    points.Add(point);
                }
            }
        }
    }
}
