using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DreamMovers
{
    /// <summary>
    /// First-person doll, one per player. Small capsule (the dolls are about 2.5 heads tall), a placeholder body that
    /// only other players see, and the thread grab (<see cref="DMGrab"/>). Hold Ctrl to crouch (60 cm, slow, silent),
    /// Shift to sprint (loud), E to climb into a wardrobe or to pocket something small. Input comes from the shared, rebindable DMControls.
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

        [Tooltip("움직이는 빠르기와 발소리. 숫자는 이 에셋에서 바꾼다.")]
        [SerializeField] DMDollSettings settings;

        // Owner-written view state the server aims the grab from.
        readonly NetworkVariable<float> pitch = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<bool> crouched = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<bool> grounded = new NetworkVariable<bool>(true, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<NetworkObjectReference> hidingSpot = new NetworkVariable<NetworkObjectReference>();

        CharacterController controller;
        NetworkTransform networkTransform;
        DMGrab grab;
        bool downed;

        /// <summary>Owner: the keys and the mouse.</summary>
        DMDollControls controls;
        DMDollSilhouette silhouette;
        DMDollMover mover;
        DMDollBody body;
        DMDollMotion motion;
        DMDollFootsteps footsteps;

        /// <summary>Tests drive the doll through this instead of the devices when it is set (owner only).</summary>
        public DMDollInput? ScriptedInput { get; set; }

        public DMGrab Grab => grab;
        /// <summary>How its body moves for the others to see (tests).</summary>
        public DMDollMotion Motion => motion;
        public DMDollSettings Settings => settings;
        /// <summary>What it took along, or null on a doll without that part.</summary>
        public DMDollEquipment Equipment { get; private set; }
        /// <summary>Its slots for tools and small things, or null on a doll without that part.</summary>
        public DMPocket Pocket { get; private set; }
        /// <summary>Throws what hangs on its thread, or null on a doll without that part.</summary>
        public DMThrow Throw { get; private set; }
        /// <summary>Shows the friends what it looks at, or null on a doll without that part.</summary>
        public DMPointer Pointer { get; private set; }
        /// <summary>What its player plays from the emote wheel, or null on a doll without that part.</summary>
        public DMDollEmote Emote { get; private set; }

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
        /// <summary>What the owner picked, from the room's player list; the first of everything until it is there.</summary>
        DMLook Look => DMGameState.Instance != null && DMGameState.Instance.TryGetPlayer(OwnerClientId, out DMPlayerEntry entry) ? entry.Look : default;
        public bool IsCrouched => crouched.Value;
        public bool IsDowned => downed;
        public bool IsHiding => HidingSpot != null;
        public bool IsGrounded => grounded.Value;
        public float Height => crouched.Value ? CrouchedHeight : StandingHeight;
        /// <summary>Horizontal speed the server measured from the synced position (m/s).</summary>
        public float ServerSpeed => footsteps.Speed;

        public DMHidingSpot HidingSpot => hidingSpot.Value.TryGet(out NetworkObject spot) ? spot.GetComponent<DMHidingSpot>() : null;

        /// <summary>The eyes: the server aims the grab and monsters look from or at here.</summary>
        public Vector3 EyePosition => transform.position + Vector3.up * (crouched.Value ? CrouchedEye : StandingEye);

        /// <summary>Server: monsters neither notice nor catch it until then (just got up alone, <see cref="DMSoloGetUp"/>).</summary>
        public bool IsSpared => Time.time < sparedUntil;
        float sparedUntil;

        public void ServerSpare(float seconds) => sparedUntil = Time.time + seconds;

        public Vector3 Center => transform.position + Vector3.up * (Height * 0.5f);

        /// <summary>Its body, ears included, is in front of the point for someone looking from eye.</summary>
        public bool Covers(Vector3 eye, Vector3 point)
        {
            const float HalfWidth = 0.3f;
            const float Ears = 0.2f;
            if (IsHiding)
            {
                return false;
            }
            Vector3 way = point - eye;
            Vector3 flat = new Vector3(way.x, 0f, way.z);
            Vector3 to = transform.position - eye;
            to.y = 0f;
            float along = Vector3.Dot(to, flat) / Mathf.Max(flat.sqrMagnitude, 1e-4f);
            if (along <= 0f || along >= 1f || (to - flat * along).sqrMagnitude > HalfWidth * HalfWidth)
            {
                return false;
            }
            float height = eye.y + way.y * along - transform.position.y;
            return height > 0f && height < Height + Ears;
        }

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
            controls = new DMDollControls(this, settings);
            silhouette = new DMDollSilhouette(this);
            controller = GetComponent<CharacterController>();
            networkTransform = GetComponent<NetworkTransform>();
            grab = GetComponent<DMGrab>();
            Equipment = GetComponent<DMDollEquipment>();
            Pocket = GetComponent<DMPocket>();
            Throw = GetComponent<DMThrow>();
            Pointer = GetComponent<DMPointer>();
            Emote = GetComponent<DMDollEmote>();
            exposures = GetComponents<IDMExposure>();
            mover = new DMDollMover(controller, settings);
            body = new DMDollBody(transform);
            motion = new DMDollMotion(transform, body, settings);
            footsteps = new DMDollFootsteps(this, settings);
        }

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            crouched.OnValueChanged += OnCrouchedChanged;
            hidingSpot.OnValueChanged += OnHidingChanged;
            grounded.OnValueChanged += OnGroundedChanged;
            body.Undress();
            body.Wear(Look);
            if (IsOwner)
            {
                Local = this;
                body.OnlyShadow(true);
                controls.Open();
            }
            footsteps.StartAt(transform.position);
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
            controls.Close();
            if (IsServer && HidingSpot != null)
            {
                HidingSpot.Release(this);
            }
        }

        void OnCrouchedChanged(bool previous, bool current)
        {
            body.Fit(current);
            if (!IsOwner)
            {
                mover.Fit(current);
            }
        }

        void OnGroundedChanged(bool previous, bool current)
        {
            if (IsServer && current && !previous && !IsHiding)
            {
                DMNoise.Report(transform.position, settings.landingNoiseRadius, gameObject, DMNoiseKind.Landing);
            }
        }

        void OnHidingChanged(NetworkObjectReference previous, NetworkObjectReference current) => ApplyHiding();

        /// <summary>Hiding on whichever machine runs it: no collision, no movement, body hidden.</summary>
        void ApplyHiding()
        {
            bool hiding = IsHiding;
            controller.enabled = !hiding;
            body.Show(!hiding);
            mover.Stop();
        }

        // ---- Owner ----

        void Update()
        {
            if (!IsSpawned)
            {
                return;
            }
            body.Wear(Look);
            if (IsOwner)
            {
                OwnerUpdate();
            }
            float voice = DMVoiceChat.Instance != null ? DMVoiceChat.Instance.LoudnessOf(OwnerClientId) : 0f;
            motion.Move(pitch.Value, voice, Emote != null ? Emote.Step(Time.deltaTime) : default, Time.deltaTime);
            if (IsServer)
            {
                footsteps.Update(Time.deltaTime);
            }
        }

        void OwnerUpdate()
        {
            // A click into the picture, or simply a gamepad in the hands.
            if (Cursor.lockState != CursorLockMode.Locked && Application.isFocused && !DMOutGameUI.BlocksGameInput
                && (DMLastInput.IsPad || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)))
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

            DMDollInput input = ScriptedInput ?? controls.Read(crouched.Value);
            if (Emote != null)
            {
                Emote.StopWhenBusy(input);
            }
            if (input.Rotate && grab.CanRotateHeld)
            {
                // The mouse turns the held item; the view stays on it.
                grab.RotateHeld(input.Look);
            }
            else if (Emote == null || Emote.Current == null)
            {
                // While it does an emote the mouse goes around the doll instead (DMEmoteView).
                // Look works even while hiding (peeking through the gap).
                transform.Rotate(0f, input.Look.x, 0f, Space.World);
                pitch.Value = Mathf.Clamp(pitch.Value - input.Look.y, -85f, 85f);
            }

            if (input.GrabPressed && !IsHiding)
            {
                if (grab.HeldTool != null)
                {
                    grab.UseTool();
                }
                else if (Pocket != null && Pocket.InHand != null)
                {
                    Pocket.TakeOutRpc();
                }
                else
                {
                    grab.TryGrab();
                }
            }
            if (Throw != null)
            {
                Throw.Step(input);
            }
            if (Pointer != null)
            {
                Pointer.Step(input);
            }
            if (input.GrabReleased)
            {
                grab.Release(input.GrabCancelled);
            }
            if (input.Turn != 0 || Mathf.Abs(input.HoldDistance) > 0.01f)
            {
                if (Pocket == null || (grab.HeldValuable != null && grab.HeldTool == null))
                {
                    grab.AdjustHoldDistance(input.Turn != 0 ? input.Turn : input.HoldDistance);
                }
                else
                {
                    Pocket.Scroll(input.Turn != 0 ? input.Turn : input.HoldDistance > 0f ? -1 : 1);
                }
            }
            if (input.Pocket > 0 && Pocket != null)
            {
                Pocket.Choose(input.Pocket - 1);
            }
            if (input.Drop && Pocket != null)
            {
                Pocket.DropRpc();
            }
            if (input.UseSlot > 0 && Equipment != null)
            {
                Equipment.UseRpc((byte)(input.UseSlot - 1));
            }
            if (input.Interact && !DMOutGameUI.BlocksGameInput)
            {
                // In front of the waiting room's wardrobe the key changes clothes (this machine only); otherwise the
                // server decides (wardrobes in the dream, the host's "into the dream" in the waiting room).
                if (grab.HeldTool != null && Pocket == null)
                {
                    grab.PutDown();
                }
                else if (DMOutfitWardrobe.InReach(this) != null && DMMyLook.CanChange && DMOutGameUI.Instance != null)
                {
                    DMOutGameUI.Instance.OpenOutfit();
                }
                else if (DMInteractable.InReach(this) is DMInteractable usable)
                {
                    usable.Use();
                }
                else if (IsHiding || Pocket == null || DMWaitingRoom.Instance != null || (grab.HeldValuable == null && DMHidingSpot.FindReachable(this) != null) || !Pocket.TryStore())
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
            if (crouched.Value && !wantCrouch && !mover.HasHeadroom())
            {
                wantCrouch = true;
            }
            if (wantCrouch != crouched.Value)
            {
                crouched.Value = wantCrouch;
                mover.Fit(wantCrouch);
            }

            bool settledOnGround = mover.Move(input, crouched.Value, grab.WalkScale);
            if (grounded.Value != settledOnGround)
            {
                grounded.Value = settledOnGround;
            }
        }

        /// <summary>A friend looks out of its eyes on this machine (<see cref="DMSpectator"/>): its body out of the way, or back.</summary>
        public void LookOut(bool through) => body.OnlyShadow(through || IsOwner);

        /// <summary>Owner: the camera stands outside its eyes (<see cref="DMEmoteView"/>), so its player sees its body; or not any more.</summary>
        public void ShowToItself(bool visible) => body.OnlyShadow(!visible);

        /// <summary>Owner: move without interpolation (wardrobes, tests).</summary>
        public void OwnerTeleport(Vector3 position, float yaw)
        {
            bool wasEnabled = controller.enabled;
            controller.enabled = false;
            networkTransform.Teleport(position, Quaternion.Euler(0f, yaw, 0f), transform.localScale);
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            Physics.SyncTransforms();
            controller.enabled = wasEnabled && !IsHiding;
            mover.Stop();
        }

        /// <summary>Owner: set the view pitch directly (tests).</summary>
        public void OwnerSetPitch(float degrees) => pitch.Value = Mathf.Clamp(degrees, -85f, 85f);

        /// <summary>Owner: crouch or stand right away (tests).</summary>
        public void OwnerSetCrouched(bool value)
        {
            crouched.Value = value;
            mover.Fit(value);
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
                mover.Fit(false);
            }
            if (intoHiding)
            {
                controller.enabled = false;
                body.Show(false);
                mover.Stop();
            }
            OwnerTeleport(position, yaw);
        }

        /// <summary>Server: a line on this doll's owner's screen.</summary>
        /// <summary>text: from DMText.Key or DMText.Pack, turned into the owner's language over there.</summary>
        public void ServerTellOwner(string text) => MessageOwnerRpc(text);

        [Rpc(SendTo.Owner)]
        void MessageOwnerRpc(string text)
        {
            DMHud.ShowMessage(DMText.Of(text));
        }

        // ---- Server ----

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
                    MessageOwnerRpc(DMText.Key("서랍장 문이 무언가에 막혀 있다"));
                }
                return;
            }
            // Climbing in with an antique on the thread is not allowed: let go first.
            if (grab.HeldValuable != null && (grab.HeldTool == null || Pocket == null))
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
            if (Pocket != null)
            {
                Pocket.ServerPutAway();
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
        /// <param name="cause">Who caught it and why, for its player to read; nothing in tests.</param>
        public void Down(DMCaughtCause cause = default)
        {
            if (!IsServer || downed)
            {
                return;
            }
            downed = true;
            DMDeeds.Add(OwnerClientId, DMDeed.Caught);
            DMSounds.PlayForEveryone(DMSoundCue.Caught, Center);
            DMRoundEffects.Moment(DMMoment.Caught, Center, Vector3.one * 0.5f);
            Debug.Log($"[DreamMovers] {name} (client {OwnerClientId}) was caught {(cause.IsKnown ? $"({cause.Monster}, {cause.Why})" : "")}");
            DMHidingSpot spot = HidingSpot;
            if (spot != null)
            {
                spot.Release(this);
            }
            if (Pocket != null)
            {
                Pocket.ServerEmpty();
            }
            grab.ServerDropHeld();
            if (DMGameMode.Instance != null)
            {
                DMGameMode.Instance.SpawnCottonBall(OwnerClientId, Center, transform.eulerAngles.y, cause);
            }
            NetworkObject.Despawn(true);
        }

        /// <summary>What eyes look for and hands grab at; see <see cref="DMDollSilhouette"/>.</summary>
        public DMBodyPoint[] BodyParts() => silhouette.Parts();

        /// <summary>Points a monster can grab; see <see cref="DMDollSilhouette"/>.</summary>
        public void GetExposedPoints(List<Vector3> points, bool includeEyes = true) => silhouette.GetExposedPoints(points, includeEyes);
    }
}
