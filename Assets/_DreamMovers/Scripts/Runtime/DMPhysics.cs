using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Traces shared by the grab, the monsters and the wardrobes. Unity has no object channels like UE, so
    /// "static" (UE WorldStatic) means a collider with no rigidbody that is not a character: walls, floors,
    /// furniture boxes and wardrobes. Carried antiques, dolls and monsters are not static.
    /// </summary>
    public static class DMPhysics
    {
        static readonly RaycastHit[] Hits = new RaycastHit[32];

        public static bool IsStatic(Collider collider)
        {
            return collider != null && !collider.isTrigger && collider.attachedRigidbody == null && !(collider is CharacterController)
                && collider.GetComponentInParent<DMMonster>() == null;
        }

        /// <summary>
        /// Static and there on every machine as soon as the map is: a part of the house. What comes over the network (a wardrobe to
        /// hide in) may turn up at another moment there, so nothing that has to be the same everywhere may look at it.
        /// </summary>
        public static bool IsOfTheHouse(Collider collider) => IsStatic(collider) && collider.GetComponentInParent<NetworkObject>() == null;

        /// <summary>Nearest hit from a to b, skipping colliders under ignore (and triggers). Everything solid counts.</summary>
        public static bool Linecast(Vector3 a, Vector3 b, Transform ignore, out RaycastHit hit)
        {
            return Cast(a, b, ignore, null, false, out hit);
        }

        /// <summary>Like Linecast, but also skips colliders under alsoIgnore.</summary>
        public static bool Linecast(Vector3 a, Vector3 b, Transform ignore, Transform alsoIgnore, out RaycastHit hit)
        {
            return Cast(a, b, ignore, alsoIgnore, false, out hit);
        }

        /// <summary>Only static geometry (see IsStatic) blocks.</summary>
        public static bool StaticLinecast(Vector3 a, Vector3 b, Transform ignore = null, Transform alsoIgnore = null)
        {
            return Cast(a, b, ignore, alsoIgnore, true, out _);
        }

        /// <summary>The nearest static geometry between them.</summary>
        public static bool StaticLinecast(Vector3 a, Vector3 b, out RaycastHit hit) => Cast(a, b, null, null, true, out hit);

        /// <summary>The nearest part of the house this way (normalized), through everything else.</summary>
        public static bool HouseRaycast(Vector3 from, Vector3 way, float distance, out RaycastHit hit)
        {
            hit = default;
            bool found = false;
            int count = Physics.RaycastNonAlloc(from, way, Hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (IsOfTheHouse(Hits[i].collider) && (!found || Hits[i].distance < hit.distance))
                {
                    hit = Hits[i];
                    found = true;
                }
            }
            return found;
        }

        /// <summary>How far a ball gets from here in this direction (normalized) before anything solid stops it, at most distance.</summary>
        public static float RoomFor(float radius, Vector3 from, Vector3 direction, float distance, Transform ignore)
        {
            int count = Physics.SphereCastNonAlloc(from, radius, direction, Hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float room = distance;
            for (int i = 0; i < count; ++i)
            {
                // One that touches from the start says 0 there, too: no room.
                if (!Hits[i].collider.transform.IsChildOf(ignore))
                {
                    room = Mathf.Min(room, Hits[i].distance);
                }
            }
            return room;
        }

        static bool Cast(Vector3 a, Vector3 b, Transform ignore, Transform alsoIgnore, bool staticOnly, out RaycastHit best)
        {
            best = default;
            Vector3 delta = b - a;
            float length = delta.magnitude;
            if (length < 1e-4f)
            {
                return false;
            }
            int count = Physics.RaycastNonAlloc(a, delta / length, Hits, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool found = false;
            for (int i = 0; i < count; ++i)
            {
                RaycastHit hit = Hits[i];
                Transform t = hit.collider.transform;
                if ((ignore != null && t.IsChildOf(ignore)) || (alsoIgnore != null && t.IsChildOf(alsoIgnore)))
                {
                    continue;
                }
                if (staticOnly && !IsStatic(hit.collider))
                {
                    continue;
                }
                if (!found || hit.distance < best.distance)
                {
                    best = hit;
                    found = true;
                }
            }
            return found;
        }
    }
}
