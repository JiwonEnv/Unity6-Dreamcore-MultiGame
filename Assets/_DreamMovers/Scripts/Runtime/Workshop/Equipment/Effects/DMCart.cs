using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A cart pulled along on the thread. It never leaves the floor and never tips; what lies in it is cushioned, and rolling
    /// it is loud. Its things are banked like any others once it stands in the delivery spot. Placeholder shapes; pivot at
    /// the tray.
    /// </summary>
    public class DMCart : DMValuable
    {
        /// <summary>The tray's height above the floor.</summary>
        public const float TrayHeight = 0.24f;
        const float WheelRadius = 0.12f;
        static readonly Vector3 Inner = new Vector3(0.9f, 0.4f, 1.2f);
        /// <summary>From the floor to the rim.</summary>
        public static readonly Vector3 OuterSize = new Vector3(1f, TrayHeight + 0.4f, 1.3f);
        static readonly Color Wood = new Color(0.55f, 0.36f, 0.2f);

        // On the prefab, not in the effect: whoever pulls it asks on their own machine, and only the server knows the effect.
        [Tooltip("바퀴 덕분에 한 사람이 끄는 힘이 이만큼 커진다 (배).")]
        [SerializeField, Min(1f)] float pullHelp = 3f;

        readonly HashSet<DMBreakable> cushioned = new HashSet<DMBreakable>();
        readonly HashSet<DMBreakable> before = new HashSet<DMBreakable>();
        readonly Collider[] hits = new Collider[64];
        DMCartEffect settings;
        float nextLook;
        float nextNoise;

        public override string DisplayName => DMText.Key("손수레");
        public override bool CanExtract => false;
        public override bool CanThrow => false;
        public override bool ShowsPrice => false;
        protected override int InitialValue => 0;
        public override int PeopleNeeded(float maxLiftKg) => 1;
        /// <summary>How many things in it are cushioned (server, tests).</summary>
        public int LoadCount => cushioned.Count;

        /// <summary>Server, before Spawn.</summary>
        public void Configure(DMCartEffect effect) => settings = effect;

        protected override void Awake()
        {
            keepOwnModel = true;
            size = OuterSize;
            massKg = 25f;
            var slick = new PhysicsMaterial("Cart wheels")
            {
                dynamicFriction = 0.02f, staticFriction = 0.02f, frictionCombine = PhysicsMaterialCombine.Minimum
            };
            Part("Tray", DMShape.Cube, Vector3.zero, new Vector3(Inner.x + 0.1f, 0.06f, Inner.z + 0.1f)).AddComponent<BoxCollider>();
            float side = Inner.y * 0.5f;
            Part("Left", DMShape.Cube, new Vector3(-Inner.x * 0.5f - 0.025f, side, 0f), new Vector3(0.05f, Inner.y, Inner.z + 0.1f)).AddComponent<BoxCollider>();
            Part("Right", DMShape.Cube, new Vector3(Inner.x * 0.5f + 0.025f, side, 0f), new Vector3(0.05f, Inner.y, Inner.z + 0.1f)).AddComponent<BoxCollider>();
            Part("Front", DMShape.Cube, new Vector3(0f, side, Inner.z * 0.5f + 0.025f), new Vector3(Inner.x, Inner.y, 0.05f)).AddComponent<BoxCollider>();
            Part("Back", DMShape.Cube, new Vector3(0f, side, -Inner.z * 0.5f - 0.025f), new Vector3(Inner.x, Inner.y, 0.05f)).AddComponent<BoxCollider>();
            foreach (float x in new[] { -0.4f, 0.4f })
            {
                foreach (float z in new[] { -0.5f, 0.5f })
                {
                    var wheel = Part("Wheel", DMShape.Sphere, new Vector3(x, WheelRadius - TrayHeight, z), Vector3.one * WheelRadius * 2f).AddComponent<SphereCollider>();
                    wheel.sharedMaterial = slick;
                }
            }
            base.Awake();
            Body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            Body.linearDamping = 1f;
        }

        GameObject Part(string name, DMShape form, Vector3 at, Vector3 full) =>
            DMShapes.AddPart(transform, name, form, at, full, form == DMShape.Sphere ? new Color(0.15f, 0.13f, 0.12f) : Wood).gameObject;

        public override float PullScale(float maxLiftKg) => pullHelp;

        /// <summary>It rolls; it is not lifted.</summary>
        public override Vector3 LimitPull(Vector3 force) => new Vector3(force.x, 0f, force.z);

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            SetCushion(cushioned, 1f);
            cushioned.Clear();
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || settings == null)
            {
                return;
            }
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 0.1f;
                CushionLoad();
            }
            Vector3 speed = Body.linearVelocity;
            speed.y = 0f;
            if (Time.time >= nextNoise && speed.magnitude > settings.quietSpeed)
            {
                nextNoise = Time.time + settings.noiseInterval;
                DMNoise.Report(transform.position, settings.noiseRadius, gameObject, DMNoiseKind.Cart);
                DMSounds.PlayForEveryone(DMSoundCue.CartRoll, transform.position);
            }
        }

        void CushionLoad()
        {
            before.Clear();
            before.UnionWith(cushioned);
            cushioned.Clear();
            // A bit above the rim, so a thing on its way down is cushioned already and the pile may stick out.
            Vector3 center = transform.TransformPoint(new Vector3(0f, Inner.y * 0.75f, 0f));
            int count = Physics.OverlapBoxNonAlloc(center, new Vector3(Inner.x, Inner.y * 1.5f, Inner.z) * 0.5f, hits, transform.rotation,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                DMBreakable load = hits[i].GetComponentInParent<DMBreakable>();
                if (load != null)
                {
                    cushioned.Add(load);
                }
            }
            before.ExceptWith(cushioned);
            SetCushion(before, 1f);
            SetCushion(cushioned, settings.cushion);
        }

        static void SetCushion(HashSet<DMBreakable> things, float cushion)
        {
            foreach (DMBreakable thing in things)
            {
                if (thing != null)
                {
                    thing.Cushion = cushion;
                }
            }
        }
    }
}
