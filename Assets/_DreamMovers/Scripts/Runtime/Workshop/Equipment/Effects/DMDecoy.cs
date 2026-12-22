using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>A thrown music box: plays for a while, calling whatever listens (<see cref="DMNoise"/>), then it is gone.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class DMDecoy : NetworkBehaviour
    {
        DMDecoyEffect settings;
        float endsAt;
        float nextNoise;

        /// <summary>Server, before Spawn.</summary>
        public void Configure(DMDecoyEffect effect) => settings = effect;

        void Awake()
        {
            var body = GetComponent<Rigidbody>();
            body.mass = 0.5f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.angularDamping = 2f;
            DMShapes.AddPart(transform, "Box", DMShape.Cube, Vector3.zero, new Vector3(0.22f, 0.14f, 0.16f), new Color(0.6f, 0.25f, 0.35f)).gameObject.AddComponent<BoxCollider>();
            DMShapes.AddPart(transform, "Dancer", DMShape.Cone, new Vector3(0f, 0.14f, 0f), new Vector3(0.09f, 0.14f, 0.09f), new Color(0.95f, 0.8f, 0.45f), 0.3f, 0.6f);
        }

        public override void OnNetworkSpawn() => endsAt = Time.time + (settings != null ? settings.seconds : 0f);

        void Update()
        {
            if (!IsSpawned || !IsServer)
            {
                return;
            }
            if (settings == null || Time.time >= endsAt)
            {
                NetworkObject.Despawn(true);
                return;
            }
            if (Time.time >= nextNoise)
            {
                nextNoise = Time.time + settings.noiseInterval;
                DMNoise.Report(transform.position, settings.noiseRadius, gameObject, DMNoiseKind.Decoy);
                DMSounds.PlayForEveryone(DMSoundCue.Decoy, transform.position);
            }
        }
    }
}
