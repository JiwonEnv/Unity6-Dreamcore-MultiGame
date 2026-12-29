using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: a tool that is held by its handle, wherever it was picked up, and whose working end follows the floor its holder
    /// looks at. Without it a thing hangs on the thread by the point it was grabbed at (<see cref="DMThreadPull"/>), any way
    /// round. Still a body pushed by forces, so it stops at furniture. One holder at a time. The numbers: <see cref="DMToolGripSettings"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMValuable))]
    public class DMToolGrip : MonoBehaviour
    {
        /// <summary>Flatter than this counts as floor or table top; steeper is a wall (the normal's y).</summary>
        const float Flat = 0.6f;
        const float WallGap = 0.15f;
        const float Drop = 3f;
        /// <summary>A holder who is put somewhere else does not throw it (m/s).</summary>
        const float FastestTarget = 12f;

        [SerializeField] DMToolGripSettings settings;

        Vector3 lastTarget;
        bool hasLastTarget;
        float takenAt;
        Vector3 surface;
        bool lowered;
        DMValuable item;
        readonly List<Collider> parts = new List<Collider>();
        CharacterController passes;

        public DMToolGripSettings Settings => settings;
        public Vector3 Tip => transform.TransformPoint(settings.tip);

        /// <summary>Server: held down on a surface, not carried and not still on its way there.</summary>
        public bool IsTouching => lowered && Tip.y - surface.y < settings.clearance + settings.touchMetres
            && new Vector2(Tip.x - surface.x, Tip.z - surface.z).magnitude < settings.farthest;

        /// <summary>Server: just picked up; it may still lie far from where it is held.</summary>
        public bool IsArriving => Time.time - takenAt < settings.arriveSeconds;

        void Awake()
        {
            item = GetComponent<DMValuable>();
        }

        /// <summary>
        /// On every machine: the handle does not catch on the body of whoever holds it, or a quick turn would leave the
        /// working end on the wrong side of them. Let go inside the body, it stays so until the two are apart.
        /// </summary>
        void FixedUpdate()
        {
            CharacterController holder = item.NumHolders > 0 ? HolderBody() : null;
            if (holder == null && passes == null)
            {
                return;
            }
            // Asked for each time: the item may build its shape later, or change it.
            GetComponentsInChildren(parts);
            if (passes != null && passes != holder && (holder != null || !Touches(passes)))
            {
                Ignore(passes, false);
                passes = null;
            }
            if (holder != null)
            {
                // Each step: Unity forgets it when the body is switched off and on, as every teleport does.
                passes = holder;
                Ignore(holder, true);
            }
        }

        CharacterController HolderBody()
        {
            foreach (DMDoll doll in DMDoll.All)
            {
                if (doll.Grab.HeldValuable == item)
                {
                    return doll.GetComponent<CharacterController>();
                }
            }
            return null;
        }

        bool Touches(Collider body)
        {
            foreach (Collider part in parts)
            {
                if (part.bounds.Intersects(body.bounds))
                {
                    return true;
                }
            }
            return false;
        }

        void Ignore(Collider body, bool ignore)
        {
            foreach (Collider part in parts)
            {
                Physics.IgnoreCollision(part, body, ignore);
            }
        }

        /// <summary>Server.</summary>
        public void Take()
        {
            takenAt = Time.time;
            hasLastTarget = false;
            lowered = false;
        }

        /// <summary>Server.</summary>
        public void LetGo() => lowered = false;

        /// <summary>Server, one physics step: toward how it should be held now. Returns how far the working end still is from there.</summary>
        public Vector3 Pull(DMDoll by, Rigidbody body)
        {
            Vector3 eye = by.EyePosition;
            Vector3 aim = by.ViewRotation * Vector3.forward;
            Quaternion facing = Quaternion.Euler(0f, by.Yaw, 0f);
            lowered = Mathf.Asin(Mathf.Clamp(-aim.y, -1f, 1f)) * Mathf.Rad2Deg >= settings.liftAbove;
            surface = SurfaceFor(eye, aim, facing * Vector3.forward);
            Vector3 tip = surface + Vector3.up * (settings.clearance + (lowered ? 0f : settings.liftMetres));

            // The handle leans to the hand, and the long side of the head lies across the view.
            Vector3 up = (eye + facing * settings.hand - tip).normalized;
            Quaternion rotation = Quaternion.LookRotation(Vector3.Cross(facing * Vector3.right, up), up);
            Vector3 middle = tip + rotation * (body.centerOfMass - settings.tip);

            // Damped against the moving target, not the world: otherwise it trails behind whoever runs.
            Vector3 targetVelocity = hasLastTarget ? Vector3.ClampMagnitude((middle - lastTarget) / Time.fixedDeltaTime, FastestTarget) : Vector3.zero;
            lastTarget = middle;
            hasLastTarget = true;
            float w = settings.frequency;
            Vector3 pull = (middle - body.worldCenterOfMass) * (w * w) + (targetVelocity - body.linearVelocity) * (2f * settings.dampingRatio * w);
            body.AddForce(Vector3.ClampMagnitude(pull, settings.maxPull) - Physics.gravity, ForceMode.Acceleration);
            DMHeldTurn.Toward(body, rotation, w, settings.dampingRatio, settings.maxTurn);
            return tip - Tip;
        }

        /// <summary>The spot it works on: what the holder looks at, within reach, and never up a wall.</summary>
        Vector3 SurfaceFor(Vector3 eye, Vector3 aim, Vector3 ahead)
        {
            Vector3 flat = new Vector3(aim.x, 0f, aim.z);
            flat = flat.sqrMagnitude > 0.0001f ? flat.normalized : ahead;
            float away = settings.farthest;
            if (DMPhysics.StaticLinecast(eye, eye + aim * (settings.farthest + Drop), out RaycastHit seen))
            {
                float distance = Vector3.Dot(seen.point - eye, flat);
                if (seen.normal.y >= Flat && distance >= settings.nearest && distance <= settings.farthest)
                {
                    return seen.point;
                }
                away = Mathf.Clamp(distance - (seen.normal.y < Flat ? WallGap : 0f), settings.nearest, settings.farthest);
            }
            if (DMPhysics.StaticLinecast(eye, eye + flat * away, out RaycastHit wall))
            {
                away = Mathf.Max(0f, wall.distance - WallGap);
            }
            Vector3 over = eye + flat * away;
            return DMPhysics.StaticLinecast(over, over + Vector3.down * Drop, out RaycastHit floor) ? floor.point : over + Vector3.down;
        }
    }
}
