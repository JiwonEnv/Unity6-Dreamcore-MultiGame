using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A weapon lying in the dream. One press takes it into the hand, where it stays until it is put down; while it is there
    /// the thread carries nothing else. Its numbers and its look are in its <see cref="DMWeaponData"/>. The server decides
    /// what a blow hits; each machine draws the weapon right in its holder's hand, without waiting for the synced position.
    /// </summary>
    [DefaultExecutionOrder(50)] // After the camera, so it does not trail behind the view.
    public class DMWeapon : DMValuable, IDMHandTool
    {
        [SerializeField] DMWeaponData data;

        readonly NetworkVariable<int> usesLeft = new NetworkVariable<int>();
        Transform look;
        Collider box;
        /// <summary>Server: who holds it.</summary>
        DMDoll holder;
        float nextUse;
        float struckAt = -100f;

        public DMWeaponData Data => data;
        public int UsesLeft => usesLeft.Value;
        public bool IsEmpty => data.uses > 0 && usesLeft.Value <= 0;
        public override string DisplayName => data.displayName;
        public override bool CanExtract => false;
        public override bool ShowsPrice => false;
        protected override int InitialValue => 0;
        public string UseLabel => data.useLabel;
        public string Status => data.uses > 0 ? $"{data.usesName} {usesLeft.Value}/{data.uses}" : null;

        protected override void Awake()
        {
            keepOwnModel = true;
            size = data.size;
            massKg = data.massKg;
            look = new GameObject("Look").transform;
            look.SetParent(transform, false);
            foreach (DMWeaponPiece piece in data.look)
            {
                DMShapes.AddPart(look, piece.name, piece.shape, piece.position, piece.size, piece.color, 0.5f, 0f, piece.euler);
            }
            var solid = new GameObject("Solid").AddComponent<BoxCollider>();
            solid.transform.SetParent(transform, false);
            solid.center = data.center;
            solid.size = data.size;
            box = solid;
            base.Awake();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (IsServer)
            {
                usesLeft.Value = data.uses;
            }
        }

        public override void AddHolder()
        {
            base.AddHolder();
            // In the hand it is only a look: it pushes nothing and nothing pushes it.
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.isKinematic = true;
            Body.interpolation = RigidbodyInterpolation.None;
            box.enabled = false;
        }

        public override void RemoveHolder()
        {
            base.RemoveHolder();
            if (NumHolders > 0)
            {
                return;
            }
            if (holder != null)
            {
                // Never let go of inside a wall the hand reached into.
                Vector3 eye = holder.EyePosition;
                Vector3 ahead = holder.ViewRotation * Vector3.forward;
                float free = DMPhysics.Linecast(eye, eye + ahead * 0.8f, holder.transform, transform, out RaycastHit wall) ? Mathf.Max(0f, wall.distance - 0.4f) : 0.4f;
                transform.position = eye + ahead * free - transform.rotation * data.center;
                Body.position = transform.position;
            }
            holder = null;
            box.enabled = true;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.isKinematic = false;
        }

        /// <summary>Whose hand it is in, on every machine.</summary>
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
            if (!IsServer)
            {
                box.enabled = by == null;
            }
            if (by == null)
            {
                look.localPosition = Vector3.zero;
                look.localRotation = Quaternion.identity;
                return;
            }
            bool mine = by.IsOwner && DMViewCamera.Instance != null;
            Vector3 eye = mine ? DMViewCamera.Instance.transform.position : by.EyePosition;
            Quaternion view = mine ? DMViewCamera.Instance.transform.rotation : by.ViewRotation;
            if (IsServer)
            {
                holder = by;
                transform.SetPositionAndRotation(by.EyePosition + by.ViewRotation * data.holdPosition, by.ViewRotation * Quaternion.Euler(data.holdEuler));
            }
            float strike = StrikePose((Time.time - struckAt) / data.strikeSeconds);
            look.SetPositionAndRotation(eye + view * (data.holdPosition + data.strikePosition * strike),
                view * Quaternion.Euler(data.holdEuler + data.strikeEuler * strike));
        }

        /// <summary>A small wind-up, a quick blow, a slower way back.</summary>
        static float StrikePose(float part)
        {
            if (part <= 0f || part >= 1f)
            {
                return 0f;
            }
            return part < 0.15f ? Mathf.Lerp(0f, -0.25f, part / 0.15f)
                : part < 0.4f ? Mathf.Lerp(-0.25f, 1f, (part - 0.15f) / 0.25f)
                : Mathf.SmoothStep(1f, 0f, (part - 0.4f) / 0.6f);
        }

        // ---- Using it ----

        public void OwnerUse()
        {
            if (!IsEmpty && Time.time - struckAt >= data.cooldown)
            {
                struckAt = Time.time;
            }
        }

        public void ServerUse(DMDoll by, Vector3 aim)
        {
            if (!IsServer || Time.time < nextUse || !DMMonster.RoundIsOn)
            {
                return;
            }
            // A little early is fine: the holder's machine counts for itself.
            nextUse = Time.time + data.cooldown * 0.9f;
            if (IsEmpty)
            {
                by.ServerTellOwner(data.emptyText);
                return;
            }
            if (data.uses > 0)
            {
                usesLeft.Value--;
            }
            DMSounds.PlayForEveryone(data.useSound, by.Center);
            DMNoise.Report(by.Center, data.noiseRadius, by.gameObject, DMNoiseKind.Weapon);
            DMMonster target = data.FindTarget(by, transform, aim, out Vector3 end);
            StrikeRpc(end);
            if (target == null)
            {
                return;
            }
            if (DMSafeZone.Contains(by.Center))
            {
                // Monsters cannot come in here, so nobody hits them from in here either.
                by.ServerTellOwner("안전한 방 안에서는 몬스터에게 통하지 않는다");
                return;
            }
            if (target.Health.ServerHit(new DMDefeatHit(data.damage, data.staggerSeconds, by.transform.position)))
            {
                DMSounds.PlayForEveryone(data.hitSound, end);
                DMNoise.Report(end, data.hitNoiseRadius, target.gameObject, DMNoiseKind.Weapon);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void StrikeRpc(Vector3 end)
        {
            // Its holder has seen the blow already.
            if (Time.time - struckAt > data.cooldown * 0.8f)
            {
                struckAt = Time.time;
            }
            data.ShowStrike(look.position, end);
        }
    }
}
