using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Draws every shard on this machine with one shared particle system: no objects, rigidbodies or garbage per shard.
    /// Shards are looks only. They bounce off the static map, never touch antiques or dolls, and are not the same from
    /// one player's screen to the next.
    /// </summary>
    public class DMShardPlayer : MonoBehaviour
    {
        const int MaxShards = 400;

        ParticleSystem particles;
        static Mesh wedge;

        /// <summary>Shards alive right now (tests).</summary>
        public int AliveCount => particles != null ? particles.particleCount : 0;

        public static DMShardPlayer Create(Transform parent, Material material)
        {
            var go = new GameObject("Shards");
            go.transform.SetParent(parent, false);
            var player = go.AddComponent<DMShardPlayer>();
            player.Build(material);
            return player;
        }

        void Build(Material material)
        {
            particles = gameObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = MaxShards;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 1f;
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
            collision.bounce = 0.3f;
            collision.dampen = 0.35f;
            collision.radiusScale = 0.5f;

            // Whole for most of its life, then gone: no pop at the end.
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0f)));

            var look = GetComponent<ParticleSystemRenderer>();
            look.renderMode = ParticleSystemRenderMode.Mesh;
            look.mesh = Wedge();
            look.alignment = ParticleSystemRenderSpace.World;
            look.sharedMaterial = material != null ? material : DMShapes.SharedMaterial;
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Emit(in DMShardBurstData burst)
        {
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
                Color shade = Color.Lerp(burst.Tint, Color.black, Random.Range(0f, 0.3f));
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

        /// <summary>A flat broken triangle, one unit across.</summary>
        static Mesh Wedge()
        {
            if (wedge != null)
            {
                return wedge;
            }
            Vector2[] outline = { new Vector2(-0.5f, -0.35f), new Vector2(0.45f, -0.2f), new Vector2(-0.1f, 0.5f) };
            const float half = 0.08f;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            void Face(params Vector3[] corners)
            {
                int first = vertices.Count;
                vertices.AddRange(corners);
                for (int i = 1; i + 1 < corners.Length; i++)
                {
                    triangles.Add(first);
                    triangles.Add(first + i);
                    triangles.Add(first + i + 1);
                }
            }
            Vector3 At(int i, float z) => new Vector3(outline[i].x, outline[i].y, z);
            Face(At(0, -half), At(2, -half), At(1, -half));
            Face(At(0, half), At(1, half), At(2, half));
            for (int i = 0; i < 3; i++)
            {
                int next = (i + 1) % 3;
                Face(At(i, -half), At(next, -half), At(next, half), At(i, half));
            }
            wedge = new Mesh { name = "DM Shard" };
            wedge.SetVertices(vertices);
            wedge.SetTriangles(triangles, 0);
            wedge.RecalculateNormals();
            wedge.RecalculateBounds();
            return wedge;
        }
    }
}
