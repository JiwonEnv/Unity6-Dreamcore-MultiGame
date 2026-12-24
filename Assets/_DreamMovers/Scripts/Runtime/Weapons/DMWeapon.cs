using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A weapon lying in the dream. One press takes it into the hand (and a slot of the pocket), where it stays until it is put
    /// away or down; while it is there
    /// the thread carries nothing else. On the floor it is a body like any other: it falls, rolls and is pushed. Its numbers
    /// and its look are in its <see cref="DMWeaponData"/>. The server decides what it hits; each machine draws it right in its
    /// holder's hand, without waiting for the synced position.
    /// </summary>
    [DefaultExecutionOrder(50)] // After the camera, so it does not trail behind the view.
    public abstract class DMWeapon : DMValuable, IDMHandTool, IDMToolHudSource
    {
        [SerializeField] DMWeaponData data;

        Collider solid;
        /// <summary>Server: when it may be used again.</summary>
        float nextUse;
        /// <summary>Server: how fast the hand is moving, for when it lets go.</summary>
        Vector3 handVelocity;
        Vector3 lastEye;

        public DMWeaponData Data => data;
        public override string DisplayName => data.displayName;
        public override bool CanExtract => false;
        public override bool ShowsPrice => false;
        protected override int InitialValue => 0;

        /// <summary>The part that is only drawn.</summary>
        protected Transform Look { get; private set; }
        /// <summary>Whose hand it is in, on every machine; null on the floor.</summary>
        protected DMDoll Holder { get; private set; }
        /// <summary>When this machine last saw it used (<see cref="Time.time"/>).</summary>
        protected float UsedAt { get; set; } = -100f;
        /// <summary>When its holder last tried in vain.</summary>
        protected float RefusedAt { get; set; } = -100f;

        /// <summary>0 right after a use, 1 when it can be used again.</summary>
        protected float Readiness => Mathf.Clamp01((Time.time - UsedAt) / data.cooldown);

        protected override void Awake()
        {
            keepOwnModel = true;
            size = data.size;
            massKg = data.massKg;
            Look = new GameObject("Look").transform;
            Look.SetParent(transform, false);
            foreach (DMWeaponPiece piece in data.look)
            {
                DMShapes.AddPart(Look, piece.name, piece.shape, piece.position, piece.size, piece.color, 0.5f, 0f, piece.euler);
            }
            solid = AddSolid();
            base.Awake();
        }

        Collider AddSolid()
        {
            var part = new GameObject("Solid");
            part.transform.SetParent(transform, false);
            if (!data.isRound)
            {
                var box = part.AddComponent<BoxCollider>();
                box.center = data.center;
                box.size = data.size;
                return box;
            }
            var rod = part.AddComponent<CapsuleCollider>();
            rod.direction = 2;
            rod.center = data.center;
            rod.radius = data.size.x * 0.5f;
            rod.height = data.size.z;
            return rod;
        }

        // ---- In the hand ----

        public override void AddHolder()
        {
            base.AddHolder();
            // In the hand it is only a look: it pushes nothing and nothing pushes it.
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.isKinematic = true;
            Body.interpolation = RigidbodyInterpolation.None;
            solid.enabled = false;
        }

        public override void RemoveHolder()
        {
            base.RemoveHolder();
            if (NumHolders > 0)
            {
                return;
            }
            Vector3 thrown = Vector3.zero;
            if (Holder != null)
            {
                // Never let go of inside a wall the hand reached into.
                Vector3 eye = Holder.EyePosition;
                Vector3 ahead = Holder.ViewRotation * Vector3.forward;
                float free = DMPhysics.Linecast(eye, eye + ahead * 0.8f, Holder.transform, transform, out RaycastHit wall) ? Mathf.Max(0f, wall.distance - 0.4f) : 0.4f;
                transform.position = eye + ahead * free - transform.rotation * data.center;
                Body.position = transform.position;
                thrown = handVelocity + ahead * data.dropSpeed;
            }
            Holder = null;
            OnLetGo();
            solid.enabled = true;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.isKinematic = false;
            Body.angularDamping = data.rollDamping;
            Body.linearVelocity = thrown;
        }

        /// <summary>Server: out of the hand (put down, caught, gone).</summary>
        protected virtual void OnLetGo() { }

        DMDoll FindHolder()
        {
            foreach (DMDoll doll in DMDoll.All)
            {
                if (doll.Grab.HeldValuable == this)
                {
                    return doll;
                }
            }
            return null;
        }

        void LateUpdate()
        {
            DMDoll by = IsSpawned && NumHolders > 0 ? FindHolder() : null;
            TrackHand(by);
            Holder = by;
            if (!IsServer)
            {
                solid.enabled = by == null && !IsPocketed;
            }
            if (by == null)
            {
                Look.localPosition = Vector3.zero;
                Look.localRotation = Quaternion.identity;
                PoseLoose();
                return;
            }
            bool mine = by.IsOwner && DMViewCamera.Instance != null;
            Vector3 eye = mine ? DMViewCamera.Instance.transform.position : by.EyePosition;
            Quaternion view = mine ? DMViewCamera.Instance.transform.rotation : by.ViewRotation;
            if (IsServer)
            {
                transform.SetPositionAndRotation(by.EyePosition + by.ViewRotation * data.holdPosition, by.ViewRotation * Quaternion.Euler(data.holdEuler));
            }
            PoseInHand(eye, view);
        }

        void TrackHand(DMDoll by)
        {
            if (by == null)
            {
                return;
            }
            Vector3 eye = by.EyePosition;
            handVelocity = by == Holder && Time.deltaTime > 0f ? Vector3.ClampMagnitude((eye - lastEye) / Time.deltaTime, 8f) : Vector3.zero;
            lastEye = eye;
        }

        /// <summary>Every machine, every frame: where the look is in the hand.</summary>
        protected abstract void PoseInHand(Vector3 eye, Quaternion view);

        /// <summary>Every machine, every frame it lies around.</summary>
        protected virtual void PoseLoose() { }

        // ---- Using it ----

        public string UseLabel => data.useLabel;
        public virtual float ServerPower => 1f;
        public abstract bool OwnerPress(DMDoll by);

        public virtual bool OwnerRelease(DMDoll by, Vector3 aim, out float power)
        {
            power = 0f;
            return false;
        }

        public virtual void OwnerCancel() { }
        public virtual void ServerHold(bool on) { }

        public void ServerUse(DMDoll by, Vector3 aim, float power)
        {
            if (!IsServer || Time.time < nextUse || !DMMonster.RoundIsOn || !ServerCanUse(by))
            {
                return;
            }
            // A little early is fine: the holder's machine counts for itself.
            nextUse = Time.time + data.cooldown * 0.9f;
            DMSounds.PlayForEveryone(data.useSound, by.Center);
            DMNoise.Report(by.Center, data.noiseRadius, by.gameObject, DMNoiseKind.Weapon);
            ServerStart(by, aim, power);
        }

        /// <summary>Server: anything that keeps it from working now (nothing left), told to the holder.</summary>
        protected virtual bool ServerCanUse(DMDoll by) => true;

        /// <summary>Server: it is used now.</summary>
        protected abstract void ServerStart(DMDoll by, Vector3 aim, float power);

        // ---- On the screen ----

        public DMToolHudData HudData => data.hud;
        public abstract DMToolHudState HudState { get; }
    }
}
