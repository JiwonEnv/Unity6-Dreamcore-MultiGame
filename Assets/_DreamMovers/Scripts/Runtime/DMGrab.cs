using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The "thread" grab: the owner picks a target and the server pulls it with a capped spring force.
    /// Forces from several holders simply add up, so an item heavier than Max Lift Kg drags along the floor for one
    /// player and lifts once a second player grabs it. The server aims from the doll's synced position and pitch, so
    /// only grab, release and hold-distance changes go over the network. Ported from the UE5 UDMGrabComponent.
    /// </summary>
    [RequireComponent(typeof(DMDoll))]
    public class DMGrab : NetworkBehaviour
    {
        [Tooltip("잡는 거리와 힘. 숫자는 이 에셋에서 바꾼다.")]
        [SerializeField] DMGrabSettings settings;

        readonly NetworkVariable<NetworkObjectReference> held = new NetworkVariable<NetworkObjectReference>();
        /// <summary>Grab point in the item's local space, synced so every machine draws the thread to the same spot.</summary>
        readonly NetworkVariable<Vector3> localGrabOffset = new NetworkVariable<Vector3>();

        /// <summary>How near the thread is to snapping, in steps: seen and heard by everyone.</summary>
        readonly NetworkVariable<byte> strain = new NetworkVariable<byte>();
        const int StrainSteps = 16;

        /// <summary>Turning messages per second at most; the mouse moves add up in between.</summary>
        const float RotateSendInterval = 1f / 30f;
        /// <summary>A single message may not turn it further than this (degrees).</summary>
        const float MaxRotatePerMessage = 180f;

        static readonly RaycastHit[] Under = new RaycastHit[8];

        DMDoll doll;
        /// <summary>May be missing: then a tool just stays in the hand.</summary>
        DMPocket pocket;
        /// <summary>Owner: degrees turned but not sent yet.</summary>
        Vector2 pendingRotation;
        float lastRotateSent;
        /// <summary>Server: the holder turned it, so it keeps this rotation against the holder's facing.</summary>
        bool orienting;
        Quaternion heldRotation;
        float holdDistance = 2f;
        DMThread thread;
        DMValuable serverHeld;
        bool trace;
        float lastTrace;

        public float MaxLiftKg => settings.maxLiftKg;
        /// <summary>How near the thread is to snapping, 0..1, on every machine.</summary>
        public float Strain => strain.Value / (float)StrainSteps;
        public float GrabRange => settings.grabRange;
        /// <summary>The closest something can hang on the thread (m from the eye).</summary>
        public float NearestHold => settings.minHoldDistance;

        /// <summary>How fast it walks under what it carries (1: as fast as with nothing), on every machine. Friends who hold it too carry their share.</summary>
        public float WalkScale
        {
            get
            {
                DMValuable item = HeldValuable;
                if (item == null || item is IDMHandTool)
                {
                    return 1f;
                }
                float share = item.MassKg / (settings.maxLiftKg * item.PullScale(settings.maxLiftKg) * Mathf.Max(1, item.NumHolders));
                return Mathf.Clamp01(settings.walkByLoad.Evaluate(share));
            }
        }

        /// <summary>What this doll holds, on every machine.</summary>
        public DMValuable HeldValuable
        {
            get
            {
                if (IsServer)
                {
                    return serverHeld != null && serverHeld.IsSpawned ? serverHeld : null;
                }
                return held.Value.TryGet(out NetworkObject item) ? item.GetComponent<DMValuable>() : null;
            }
        }

        void Awake()
        {
            doll = GetComponent<DMDoll>();
            pocket = GetComponent<DMPocket>();
            thread = new DMThread(transform, settings);
            trace = DMArgs.Has("dmgrabtrace");
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer)
            {
                ServerDropHeld();
            }
        }

        Vector3 ViewLocation => doll.EyePosition;
        Vector3 AimDirection => doll.ViewRotation * Vector3.forward;

        /// <summary>From the lower right of the view, like a hand casting the thread.</summary>
        Vector3 ThreadStart
        {
            get
            {
                Quaternion aim = doll.ViewRotation;
                return ViewLocation + aim * new Vector3(0.18f, -0.18f, 0.3f);
            }
        }

        /// <summary>What the doll is aiming at within grab range (HUD and the owner's grab).</summary>
        public DMValuable TraceForValuable(out Vector3 hitPoint)
        {
            hitPoint = default;
            Vector3 start = ViewLocation;
            if (!DMPhysics.Linecast(start, start + AimDirection * settings.grabRange, transform, out RaycastHit hit))
            {
                return null;
            }
            DMValuable valuable = hit.collider.GetComponentInParent<DMValuable>();
            if (valuable != null)
            {
                hitPoint = hit.point;
            }
            return valuable;
        }

        public DMValuable TraceForValuable() => TraceForValuable(out _);

        /// <summary>What it holds, else what it looks at within reach.</summary>
        public DMValuable HeldOrAimedAt
        {
            get
            {
                DMValuable held = HeldValuable;
                return held != null ? held : TraceForValuable();
            }
        }

        /// <summary>What it holds, when that is something that stays in the hand; else null.</summary>
        public IDMHandTool HeldTool => HeldValuable as IDMHandTool;

        // ---- Owner input ----

        public void TryGrab()
        {
            DMValuable target = TraceForValuable(out Vector3 point);
            if (target != null)
            {
                holdDistance = Mathf.Clamp(Vector3.Distance(ViewLocation, point), settings.minHoldDistance, settings.maxHoldDistance);
                GrabRpc(target.NetworkObject, point);
            }
        }

        /// <summary>The button came up: whatever hangs on the thread is let go. A tool stays in the hand, and may be used by this.</summary>
        /// <param name="cancelled">Input was cut off: a tool is not used.</param>
        public void Release(bool cancelled = false)
        {
            IDMHandTool tool = HeldTool;
            if (tool != null)
            {
                if (cancelled)
                {
                    tool.OwnerCancel();
                    HoldToolRpc(false);
                }
                else if (tool.OwnerRelease(doll, AimDirection, out float power))
                {
                    UseToolRpc(AimDirection, power);
                }
                else
                {
                    HoldToolRpc(false);
                }
            }
            ReleaseRpc();
        }

        /// <summary>The button went down with a tool in the hand.</summary>
        public void UseTool()
        {
            IDMHandTool tool = HeldTool;
            if (tool == null)
            {
                return;
            }
            if (tool.OwnerPress(doll))
            {
                UseToolRpc(AimDirection, 1f);
            }
            else
            {
                HoldToolRpc(true);
            }
        }

        /// <summary>Lay down what is in the hand.</summary>
        public void PutDown() => PutDownRpc();

        public void AdjustHoldDistance(float direction)
        {
            if (HeldValuable == null || Mathf.Approximately(direction, 0f))
            {
                return;
            }
            holdDistance = Mathf.Clamp(holdDistance + Mathf.Sign(direction) * settings.holdDistanceStep, settings.minHoldDistance, settings.maxHoldDistance);
            SetHoldDistanceRpc(holdDistance);
        }

        /// <summary>This doll holds something that has the <see cref="DMRotatable"/> part.</summary>
        public bool CanRotateHeld
        {
            get
            {
                DMValuable item = HeldValuable;
                return item != null && item.Rotatable != null && item.Rotatable.enabled;
            }
        }

        /// <summary>Owner: turn the held item by this much look (degrees; x right, y up).</summary>
        public void RotateHeld(Vector2 look)
        {
            DMValuable item = HeldValuable;
            if (item != null && item.Rotatable != null)
            {
                pendingRotation += look * item.Rotatable.Preset.degreesPerLookDegree;
            }
        }

        void SendRotation()
        {
            if (pendingRotation == Vector2.zero || Time.unscaledTime - lastRotateSent < RotateSendInterval)
            {
                return;
            }
            lastRotateSent = Time.unscaledTime;
            RotateRpc(pendingRotation);
            pendingRotation = Vector2.zero;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void RotateRpc(Vector2 degrees) => ServerRotate(degrees);

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void GrabRpc(NetworkObjectReference target, Vector3 worldGrabPoint)
        {
            if (target.TryGet(out NetworkObject item))
            {
                ServerGrab(item.GetComponent<DMValuable>(), worldGrabPoint);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void ReleaseRpc()
        {
            // Decided here: right after a tool is taken the owner does not see it in the hand yet.
            if (!(serverHeld is IDMHandTool))
            {
                ServerDropHeld();
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void PutDownRpc() => ServerDropHeld();

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void UseToolRpc(Vector3 aim, float power)
        {
            if (HeldTool is IDMHandTool tool)
            {
                // Never more than the button has really been held for.
                ServerUseTool(aim, Mathf.Min(power, tool.ServerPower));
                tool.ServerHold(false);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void HoldToolRpc(bool on) => HeldTool?.ServerHold(on);

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void SetHoldDistanceRpc(float distance) => holdDistance = Mathf.Clamp(distance, settings.minHoldDistance, settings.maxHoldDistance);

        // ---- Server ----

        /// <summary>
        /// Server: rejected unless the point is on the target, within reach, in plain view, and the holder is up and
        /// not hiding. Public so tests can send crafted requests. Returns whether the grab was accepted.
        /// </summary>
        public bool ServerGrab(DMValuable target, Vector3 worldGrabPoint)
        {
            if (!ServerReaches(target, worldGrabPoint))
            {
                return false;
            }
            if (pocket != null && target is IDMHandTool && !pocket.ServerMakeRoom(target))
            {
                return false;
            }
            if (pocket != null && HeldTool != null)
            {
                pocket.ServerPutAway();
            }
            Take(target, worldGrabPoint);
            return true;
        }

        /// <summary>Server: whether this doll could take hold of it at that point now.</summary>
        public bool ServerReaches(DMValuable target, Vector3 worldGrabPoint)
        {
            if (!IsServer || target == null || !target.IsSpawned || target.IsExtracted || target.IsPocketed)
            {
                return false;
            }
            if (doll.IsHiding || doll.IsDowned)
            {
                Debug.Log($"[DreamMovers] {name}: grab rejected, the doll is hiding or down");
                return false;
            }
            if (target is IDMHandTool && target.NumHolders > 0)
            {
                // Somebody's hand is on it.
                return false;
            }
            // The client traced against a slightly older world; allow some slack but no grabbing across the map.
            Vector3 view = ViewLocation;
            float distance = Vector3.Distance(view, worldGrabPoint);
            if (distance > settings.grabRange * 1.5f)
            {
                Debug.Log($"[DreamMovers] {name}: grab rejected, point {distance:0.00} m away");
                return false;
            }
            // The point has to be on the item, so the item itself is within reach too.
            float toSurface = float.MaxValue;
            foreach (Collider part in target.GetComponentsInChildren<Collider>())
            {
                toSurface = Mathf.Min(toSurface, Vector3.Distance(part.ClosestPoint(worldGrabPoint), worldGrabPoint));
            }
            if (toSurface > settings.grabPointTolerance)
            {
                Debug.Log($"[DreamMovers] {name}: grab rejected, point {toSurface:0.00} m from {target.DisplayName}");
                return false;
            }
            // And nothing solid (a wall, another item) between the eyes and that point.
            Vector3 past = worldGrabPoint + (worldGrabPoint - view).normalized * 0.05f;
            if (DMPhysics.Linecast(view, past, transform, out RaycastHit hit) && !hit.collider.transform.IsChildOf(target.transform))
            {
                Debug.Log($"[DreamMovers] {name}: grab rejected, {hit.collider.name} is in the way");
                return false;
            }

            return true;
        }

        /// <summary>Server: out of the doll's own pocket, so nothing to check.</summary>
        public void ServerHold(DMValuable item) => Take(item, item.transform.position);

        void Take(DMValuable target, Vector3 worldGrabPoint)
        {
            ServerDropHeld();
            serverHeld = target;
            held.Value = target.NetworkObject;
            localGrabOffset.Value = target.transform.InverseTransformPoint(worldGrabPoint);
            holdDistance = Mathf.Clamp(Vector3.Distance(ViewLocation, worldGrabPoint), settings.minHoldDistance, settings.maxHoldDistance);
            orienting = false;
            target.SetLastHolder(OwnerClientId);
            target.AddHolder();
        }

        /// <summary>Server: use the tool in the hand that way, with this much power (0..1).</summary>
        public void ServerUseTool(Vector3 aim, float power = 1f)
        {
            float length = aim.magnitude;
            if (IsServer && HeldValuable is IDMHandTool tool && !doll.IsDowned && !doll.IsHiding && float.IsFinite(length) && length > 0.01f && float.IsFinite(power))
            {
                tool.ServerUse(doll, aim / length, Mathf.Clamp01(power));
            }
        }

        /// <summary>Server: tests set the hold distance directly.</summary>
        public void ServerSetHoldDistance(float distance) => holdDistance = Mathf.Clamp(distance, settings.minHoldDistance, settings.maxHoldDistance);

        /// <summary>
        /// Server: turn the held item as its holder sees it. From the first turn on it keeps that side toward the holder
        /// (walking around carries it along) until it is let go; before that it just hangs on the thread. With two
        /// holders the last one to turn it decides.
        /// </summary>
        public void ServerRotate(Vector2 degrees)
        {
            if (!IsServer || !CanRotateHeld || !float.IsFinite(degrees.x) || !float.IsFinite(degrees.y))
            {
                return;
            }
            degrees = Vector2.ClampMagnitude(degrees, MaxRotatePerMessage);
            if (!orienting)
            {
                foreach (DMDoll other in DMDoll.All)
                {
                    if (other.Grab != this && other.Grab.serverHeld == serverHeld)
                    {
                        other.Grab.orienting = false;
                    }
                }
                heldRotation = Quaternion.Inverse(HolderFacing) * serverHeld.Body.rotation;
                orienting = true;
            }
            // The side facing the holder follows the mouse: right turns it right, up rolls it up.
            heldRotation = Quaternion.AngleAxis(-degrees.x, Vector3.up) * Quaternion.AngleAxis(degrees.y, Vector3.right) * heldRotation;
        }

        Quaternion HolderFacing => Quaternion.Euler(0f, doll.Yaw, 0f);

        public void ServerDropHeld()
        {
            if (!IsServer)
            {
                return;
            }
            if (serverHeld != null && serverHeld.IsSpawned)
            {
                serverHeld.RemoveHolder();
            }
            serverHeld = null;
            orienting = false;
            if (IsSpawned)
            {
                held.Value = default;
                strain.Value = 0;
            }
        }

        void FixedUpdate()
        {
            // ReferenceEquals: a held item that shattered is destroyed, and Unity's == then says null too, which would
            // skip the clean-up below and leave the synced "held" pointing at a dead object.
            if (!IsSpawned || !IsServer || ReferenceEquals(serverHeld, null))
            {
                return;
            }
            // The item may have been banked or shattered by someone else.
            if (serverHeld == null || !serverHeld.IsSpawned || serverHeld.IsExtracted)
            {
                serverHeld = null;
                orienting = false;
                held.Value = default;
                strain.Value = 0;
                return;
            }
            if (!(serverHeld is IDMHandTool))
            {
                // A tool is in the hand, not on the thread.
                ApplyForce();
            }
        }

        void ApplyForce()
        {
            Rigidbody body = serverHeld.Body;
            Vector3 grabPoint = serverHeld.transform.TransformPoint(localGrabOffset.Value);
            Vector3 target = ViewLocation + AimDirection * holdDistance;
            Vector3 offset = target - grabPoint;
            if (offset.magnitude > settings.breakDistance)
            {
                DMSounds.PlayForEveryone(DMSoundCue.ThreadSnap, grabPoint);
                ServerDropHeld();
                return;
            }
            if (StandsOnHeld())
            {
                ServerDropHeld();
                return;
            }
            strain.Value = (byte)Mathf.RoundToInt(offset.magnitude / settings.breakDistance * StrainSteps);

            // Mass-scaled damped spring, so light and heavy items feel equally responsive until the cap kicks in.
            // Gravity compensation is shared between holders; otherwise two holders would fling light items upward.
            float mass = serverHeld.MassKg;
            int holders = Mathf.Max(1, serverHeld.NumHolders);
            Vector3 pointVelocity = body.GetPointVelocity(grabPoint);
            Vector3 accel = offset * (settings.springFrequency * settings.springFrequency)
                - pointVelocity * (2f * settings.springDampingRatio * settings.springFrequency)
                - Physics.gravity / holders;

            // The cap is what makes heavy items a two-person job.
            float strength = settings.maxLiftKg * serverHeld.PullScale(settings.maxLiftKg);
            Vector3 force = serverHeld.LimitPull(Vector3.ClampMagnitude(accel * mass, strength * Physics.gravity.magnitude));
            if (orienting)
            {
                // Pulled as a whole: a pull at the grab point would keep twisting it out of the rotation it is held at.
                body.AddForce(force, ForceMode.Force);
                ApplyTurn(body, mass, holders);
            }
            else
            {
                body.AddForceAtPosition(force, grabPoint, ForceMode.Force);
            }
            if (trace && Time.time - lastTrace > 0.5f)
            {
                lastTrace = Time.time;
                Debug.Log($"[GrabTrace] {name} holds {serverHeld.DisplayName} ({mass} kg, {holders} holders): offset {offset} force {force} " +
                    $"kinematic {body.isKinematic} sleeping {body.IsSleeping()} velocity {body.linearVelocity} at {body.position}");
            }
        }

        /// <summary>Nobody holds on to what they stand on: the thread hangs on the doll itself, which would fly off with it.</summary>
        bool StandsOnHeld()
        {
            const float radius = 0.2f;
            const float above = 0.4f;
            const float below = 0.3f;
            Vector3 from = doll.transform.position + Vector3.up * above;
            int count = Physics.SphereCastNonAlloc(from, radius, Vector3.down, Under, above + below - radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                // Distance 0: beside the doll, not under it.
                if (Under[i].distance > 0f && Under[i].rigidbody == serverHeld.Body)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>A capped, damped turn toward the rotation it is held at. Too heavy to lift alone also turns slowly alone.</summary>
        void ApplyTurn(Rigidbody body, float mass, int holders)
        {
            DMRotatePreset preset = serverHeld.Rotatable.Preset;
            Quaternion delta = HolderFacing * heldRotation * Quaternion.Inverse(body.rotation);
            if (delta.w < 0f)
            {
                delta = new Quaternion(-delta.x, -delta.y, -delta.z, -delta.w);
            }
            delta.ToAngleAxis(out float degrees, out Vector3 axis);
            Vector3 error = degrees < 0.01f ? Vector3.zero : axis * (degrees * Mathf.Deg2Rad);
            float w = preset.frequency;
            Vector3 accel = error * (w * w) - body.angularVelocity * (2f * preset.dampingRatio * w);
            float strength = Mathf.Min(1f, settings.maxLiftKg * serverHeld.PullScale(settings.maxLiftKg) * holders / mass);
            body.AddTorque(Vector3.ClampMagnitude(accel, preset.maxAcceleration * strength), ForceMode.Acceleration);
        }

        void LateUpdate()
        {
            if (IsSpawned && IsOwner)
            {
                SendRotation();
            }
            DMValuable item = HeldValuable;
            if (item == null || item is IDMHandTool)
            {
                pendingRotation = Vector2.zero;
                thread.Hide();
                return;
            }
            thread.Draw(ThreadStart, item.transform.TransformPoint(localGrabOffset.Value), Strain, Time.deltaTime);
        }
    }
}
