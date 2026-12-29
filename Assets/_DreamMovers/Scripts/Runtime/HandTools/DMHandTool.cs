using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A tool lying in the dream. One press takes it into the hand (and a slot of the pocket), where it stays until it is put
    /// away or down; while it is there the thread carries nothing else. On the floor it is a body like any other: it falls,
    /// rolls and is pushed. Its look and size are in its <see cref="DMHandToolData"/>; what it does is a part
    /// of its own (<see cref="DMToolWork"/>); without one it is only carried. Each machine draws it right in its holder's hand, without waiting
    /// for the synced position.
    /// </summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(50)] // After the camera, so it does not trail behind the view.
    public class DMHandTool : DMValuable, IDMHandTool, IDMToolHudSource
    {
        [SerializeField] DMHandToolData data;

        Collider solid;
        /// <summary>Server: how fast the hand is moving, for when it lets go.</summary>
        Vector3 handVelocity;
        Vector3 lastEye;

        public DMHandToolData ToolData => data;
        public override string DisplayName => data.displayName;
        public override bool CanExtract => false;
        public override bool CanThrow => false;
        public override bool ShowsPrice => false;
        protected override int InitialValue => 0;

        /// <summary>The part that is only drawn.</summary>
        public Transform Look { get; private set; }
        /// <summary>Whose hand it is in, on every machine; null on the floor.</summary>
        public DMDoll Holder { get; private set; }
        /// <summary>How often it can be used, if that is limited; else null.</summary>
        public DMUses Uses { get; private set; }
        /// <summary>What it does; null: nothing.</summary>
        public DMToolWork Work { get; private set; }

        protected override void Awake()
        {
            keepOwnModel = true;
            size = data.size;
            massKg = data.massKg;
            Look = new GameObject("Look").transform;
            Look.SetParent(transform, false);
            foreach (DMToolPiece piece in data.look)
            {
                DMShapes.AddPart(Look, piece.name, piece.shape, piece.position, piece.size, piece.color, 0.5f, 0f, piece.euler);
            }
            solid = AddSolid();
            base.Awake();
            Work = TryGetComponent(out DMToolWork work) ? work : null;
            if (Work != null)
            {
                Work.SetUp(this);
            }
        }

        /// <summary>Everything in this dream that does this kind of work.</summary>
        public static IEnumerable<T> All<T>() where T : DMToolWork => DMValuable.All.OfType<DMHandTool>().Select(t => t.Work).OfType<T>();

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            Uses = TryGetComponent(out DMUses uses) ? uses : null;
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
            if (Work != null)
            {
                Work.OnLetGo();
            }
            solid.enabled = true;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.isKinematic = false;
            Body.angularDamping = data.rollDamping;
            Body.linearVelocity = thrown;
        }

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
                if (Work != null)
                {
                    Work.PoseLoose();
                }
                return;
            }
            bool mine = by.IsOwner && DMViewCamera.Instance != null && DMViewCamera.Instance.InOwnEyes;
            Vector3 eye = mine ? DMViewCamera.Instance.transform.position : by.EyePosition;
            Quaternion view = mine ? DMViewCamera.Instance.transform.rotation : by.ViewRotation;
            if (IsServer)
            {
                transform.SetPositionAndRotation(by.EyePosition + by.ViewRotation * data.holdPosition, by.ViewRotation * Quaternion.Euler(data.holdEuler));
            }
            if (Work != null)
            {
                Work.PoseInHand(eye, view);
            }
            else
            {
                Look.SetPositionAndRotation(eye + view * data.holdPosition, view * Quaternion.Euler(data.holdEuler));
            }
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

        // ---- Using it ----

        public string UseLabel => data.useLabel;
        public float ServerPower => Work != null ? Work.ServerPower : 0f;
        public bool OwnerPress(DMDoll by) => Work != null && Work.OwnerPress(by);

        public bool OwnerRelease(DMDoll by, Vector3 aim, out float power)
        {
            power = 0f;
            return Work != null && Work.OwnerRelease(by, aim, out power);
        }

        public void OwnerCancel()
        {
            if (Work != null)
            {
                Work.OwnerCancel();
            }
        }

        public void ServerHold(bool on)
        {
            if (Work != null)
            {
                Work.ServerHold(on);
            }
        }

        public void ServerUse(DMDoll by, Vector3 aim, float power)
        {
            if (Work != null)
            {
                Work.ServerUse(by, aim, power);
            }
        }

        // ---- On the screen ----

        public DMToolHudData HudData => data.hud;
        public DMToolHudState HudState => Work != null ? Work.HudState : new DMToolHudState { Charge = -1f, Readiness = 1f, RefusedAt = -100f };
    }
}
