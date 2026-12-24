using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A shot in the air: a small real body that drops, bounces off walls and shoves what it meets. Every machine flies its
    /// own from the same start; the one the server flies also hurts monsters, and things crack from it like from any other
    /// knock (<see cref="DMImpactSensor"/>, server only). A short while after its first knock it is gone; nobody picks it up.
    /// </summary>
    public class DMWeaponShot : MonoBehaviour
    {
        /// <summary>"Ignore Raycast": one lying on an antique is never in the way of a hand or an eye.</summary>
        const int Layer = 2;
        const float MostSeconds = 8f;
        const float ShrinkSeconds = 0.4f;
        const float QuietSpeed = 1.5f;

        DMRangedWeaponData data;
        DMDoll by;
        Vector3 shotFrom;
        bool judges;
        Rigidbody body;
        Vector3 fullSize;
        Vector3 lastPosition;
        Vector3 lastVelocity;
        float goneAt;
        float nextTick;
        bool knocked;
        bool struck;

        /// <param name="judges">Server: this is the one that counts.</param>
        public static DMWeaponShot Fly(DMRangedWeaponData data, DMDoll by, Vector3 from, Vector3 velocity, bool judges = false)
        {
            MeshRenderer look = DMShapes.AddPart(null, "Shot", DMShape.Cylinder, from, new Vector3(data.shotSize.x, data.shotSize.y, data.shotSize.x), data.shotColor, 0.4f);
            GameObject root = look.gameObject;
            root.layer = Layer;
            root.transform.rotation = Quaternion.LookRotation(velocity) * Quaternion.Euler(80f, 0f, 0f);
            var disc = root.AddComponent<MeshCollider>();
            disc.sharedMesh = DMShapes.GetMesh(DMShape.Cylinder);
            disc.convex = true;
            disc.material = new PhysicsMaterial("Shot") { bounciness = data.bounce, bounceCombine = PhysicsMaterialCombine.Maximum, dynamicFriction = 0.4f, staticFriction = 0.4f };
            if (by != null)
            {
                Physics.IgnoreCollision(disc, by.GetComponent<CharacterController>());
            }
            var shot = root.AddComponent<DMWeaponShot>();
            shot.data = data;
            shot.by = by;
            shot.shotFrom = by != null ? by.Center : from;
            shot.judges = judges;
            shot.fullSize = root.transform.localScale;
            shot.lastPosition = from;
            shot.lastVelocity = velocity;
            shot.goneAt = Time.time + MostSeconds;
            shot.body = root.AddComponent<Rigidbody>();
            shot.body.mass = data.shotMassKg;
            shot.body.useGravity = false;
            shot.body.linearDamping = 0f;
            shot.body.maxLinearVelocity = 100f;
            shot.body.interpolation = RigidbodyInterpolation.Interpolate;
            shot.body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            shot.body.linearVelocity = velocity;
            shot.body.angularVelocity = root.transform.right * 25f;
            return shot;
        }

        void OnDestroy()
        {
            var disc = GetComponent<MeshCollider>();
            if (disc != null)
            {
                Destroy(disc.sharedMaterial);
            }
        }

        void FixedUpdate()
        {
            body.AddForce(Physics.gravity * data.drop, ForceMode.Acceleration);
            Vector3 position = body.position;
            if (!struck && lastVelocity.magnitude >= data.hurtSpeed)
            {
                MeetMonsters(lastPosition, position);
            }
            lastPosition = body.position;
            lastVelocity = body.linearVelocity;
        }

        /// <summary>Checked along the way itself: the horse is longer than its collider, and a near miss still counts.</summary>
        void MeetMonsters(Vector3 from, Vector3 to)
        {
            DMMonster first = null;
            Vector3 point = default;
            Vector3 axis = default;
            float soonest = float.MaxValue;
            foreach (DMMonster monster in DMMonster.All)
            {
                if (DMWeaponAim.CanBeHit(monster) && DMWeaponAim.Touches(monster, from, to, data.shotSize.x * 0.5f + data.aimHelp, out Vector3 at, out Vector3 inside, out float along) && along < soonest)
                {
                    first = monster;
                    point = at;
                    axis = inside;
                    soonest = along;
                }
            }
            if (first == null)
            {
                return;
            }
            struck = true;
            if (judges)
            {
                data.ServerStrike(first, point, lastVelocity, shotFrom, by);
            }
            Knock(point, lastVelocity.magnitude);
            // Off its body, unless its collider has thrown it back already.
            Vector3 away = point - axis;
            away.y = 0f;
            Vector3 velocity = body.linearVelocity;
            if (away.sqrMagnitude > 1e-6f && Vector3.Dot(velocity, away) < 0f)
            {
                body.position = point + away.normalized * data.shotSize.x;
                body.linearVelocity = Vector3.Reflect(velocity, away.normalized) * data.bounce;
            }
        }

        void OnCollisionEnter(Collision collision)
        {
            if (collision.contactCount > 0)
            {
                Knock(collision.GetContact(0).point, collision.relativeVelocity.magnitude);
            }
        }

        /// <summary>On this machine: a tick, and at the first one a few crumbs.</summary>
        void Knock(Vector3 point, float speed)
        {
            if (!knocked)
            {
                knocked = true;
                goneAt = Time.time + data.vanishSeconds;
                if (DMRoundEffects.Shards != null)
                {
                    DMRoundEffects.Shards.Emit(new DMShardBurstData
                    {
                        Position = point, Rotation = Quaternion.identity, Size = Vector3.one * 0.05f, Tint = data.shotColor, Count = 3, PieceSize = 0.03f, Speed = 1.5f, Lifetime = 0.8f
                    });
                }
            }
            if (speed > QuietSpeed && Time.time >= nextTick)
            {
                nextTick = Time.time + 0.08f;
                DMSounds.Play(DMSoundCue.Bump, point, Mathf.Clamp(speed / 30f, 0.15f, 0.8f));
            }
        }

        void Update()
        {
            float left = goneAt - Time.time;
            if (left <= 0f)
            {
                Destroy(gameObject);
            }
            else if (left < ShrinkSeconds)
            {
                transform.localScale = fullSize * (left / ShrinkSeconds);
            }
        }
    }
}
