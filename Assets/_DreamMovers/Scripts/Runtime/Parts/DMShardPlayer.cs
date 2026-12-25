using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Draws every shard on this machine with one shared particle system for each shape: no objects, rigidbodies or garbage per shard.
    /// Shards are looks only. They bounce off the static map, never touch antiques or dolls, and are not the same from
    /// one player's screen to the next.
    /// </summary>
    public class DMShardPlayer : MonoBehaviour
    {
        const int MaxShards = 400;

        /// <summary>By <see cref="DMPieceShape"/>.</summary>
        readonly ParticleSystem[] systems = new ParticleSystem[3];

        /// <summary>Pieces alive right now (tests).</summary>
        public int AliveCount
        {
            get
            {
                int alive = 0;
                foreach (ParticleSystem system in systems)
                {
                    alive += system != null ? system.particleCount : 0;
                }
                return alive;
            }
        }

        public static DMShardPlayer Create(Transform parent, Material lit, Material glowing)
        {
            var go = new GameObject("Shards");
            go.transform.SetParent(parent, false);
            var player = go.AddComponent<DMShardPlayer>();
            for (int i = 0; i < player.systems.Length; i++)
            {
                var shape = (DMPieceShape)i;
                player.systems[i] = Build(go.transform, shape, shape == DMPieceShape.Spark ? glowing : lit);
            }
            return player;
        }

        static ParticleSystem Build(Transform parent, DMPieceShape kind, Material material)
        {
            bool floats = kind == DMPieceShape.Puff;
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(parent, false);
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = MaxShards;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = floats ? 0.12f : 1f;
            main.startRotation3D = true;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;

            ParticleSystem.CollisionModule collision = particles.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.quality = ParticleSystemCollisionQuality.High;
            collision.enableDynamicColliders = false;
            collision.bounce = floats ? 0f : 0.3f;
            collision.dampen = 0.35f;
            collision.radiusScale = 0.5f;

            // Whole for most of its life, then gone: no pop at the end.
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0f)));

            // The air stops cotton soon after it bursts out.
            ParticleSystem.LimitVelocityOverLifetimeModule air = particles.limitVelocityOverLifetime;
            air.enabled = floats;
            air.limit = 0.35f;
            air.dampen = 0.12f;

            var look = go.GetComponent<ParticleSystemRenderer>();
            look.renderMode = ParticleSystemRenderMode.Mesh;
            look.mesh = DMPieceMeshes.Of(kind);
            look.alignment = ParticleSystemRenderSpace.World;
            look.sharedMaterial = material != null ? material : DMShapes.SharedMaterial;
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return particles;
        }

        public void Emit(in DMShardBurstData burst)
        {
            ParticleSystem particles = systems[Mathf.Min((int)burst.Shape, systems.Length - 1)];
            // Emit wakes a stopped system; Play keeps it simulating between bursts at no cost while empty.
            if (!particles.isPlaying)
            {
                particles.Play();
            }
            for (int i = 0; i < burst.Count; i++)
            {
                Vector3 local = Vector3.Scale(burst.Size * 0.5f, new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f)));
                Vector3 outward = burst.Rotation * local;
                Vector3 velocity = (outward.normalized + Random.insideUnitSphere * 0.6f + Vector3.up * 0.7f) * (burst.Speed * Random.Range(0.4f, 1f));
                Color shade = Color.Lerp(burst.Tint, Color.black, Random.Range(0f, burst.Shape == DMPieceShape.Shard ? 0.3f : 0.08f));
                var one = new ParticleSystem.EmitParams
                {
                    position = burst.Position + outward,
                    velocity = velocity,
                    startColor = shade,
                    startSize = burst.PieceSize * Random.Range(0.5f, 1.2f),
                    startLifetime = burst.Lifetime * Random.Range(0.7f, 1f),
                    rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f)),
                    angularVelocity3D = Random.insideUnitSphere * 180f
                };
                particles.Emit(one, 1);
            }
        }
    }
}
