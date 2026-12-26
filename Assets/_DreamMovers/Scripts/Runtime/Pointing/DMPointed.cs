using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>One thing somebody pointed at: where, what it is called, and until when it shows.</summary>
    public class DMPointed
    {
        static readonly Collider[] Near = new Collider[32];

        readonly Vector3 at;
        /// <summary>Goes along with it: an item is carried away, a friend walks on. Null for a place.</summary>
        readonly Transform follows;
        readonly Vector3 offset;
        readonly bool followed;

        /// <summary>What it is, in this player's language.</summary>
        public string Name { get; }
        public bool IsDanger { get; }
        public float StartedAt { get; } = Time.time;
        /// <summary>What it stood on is gone (delivered, broken, caught).</summary>
        public bool IsGone => followed && (follows == null || !follows.gameObject.activeInHierarchy);
        public Vector3 Position => follows != null ? follows.TransformPoint(offset) : at;

        /// <param name="target">What was hit, or null for a wall, the floor, a place.</param>
        public DMPointed(Vector3 at, NetworkObject target)
        {
            this.at = at;
            if (target != null && target.TryGetComponent(out DMMonster monster))
            {
                // Stays where it was seen: a mark that ran along would show it through the walls.
                Name = monster.DisplayName;
                IsDanger = true;
                return;
            }
            if (target != null)
            {
                follows = target.transform;
                followed = true;
                offset = follows.InverseTransformPoint(at);
            }
            Name = NameOf(target, at);
        }

        static string NameOf(NetworkObject target, Vector3 at)
        {
            if (target == null)
            {
                return DMEscapePoint.Instance != null && DMEscapePoint.Instance.Contains(at) ? DMText.Of("오르골") : Here(at);
            }
            if (target.TryGetComponent(out DMValuable item))
            {
                return item.Title;
            }
            if (target.TryGetComponent(out DMDoll doll) && DMGameState.Instance != null && DMGameState.Instance.TryGetPlayer(doll.OwnerClientId, out DMPlayerEntry friend))
            {
                return friend.Name.ToString();
            }
            return target.TryGetComponent<DMHidingSpot>(out _) ? DMText.Of("서랍장") : Here(at);
        }

        static string Here(Vector3 at)
        {
            string room = DMPlaces.NameAt(at);
            return room != null ? DMText.With($"여기  ·  {room}") : DMText.Of("여기");
        }

        /// <summary>What someone who looks from there that way points at. False when there is nothing that far.</summary>
        public static bool Look(Vector3 from, Vector3 direction, DMPointSettings settings, Transform ignore, out Vector3 at, out NetworkObject target)
        {
            at = default;
            target = null;
            if (!DMPhysics.Linecast(from, from + direction * settings.distance, ignore, out RaycastHit hit))
            {
                return false;
            }
            at = hit.point;
            target = Spawned(hit.collider);
            if (target == null)
            {
                target = NearestItem(ref at, settings.forgiving);
            }
            return true;
        }

        static NetworkObject NearestItem(ref Vector3 at, float within)
        {
            int count = Physics.OverlapSphereNonAlloc(at, within, Near, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            NetworkObject nearest = null;
            float best = float.PositiveInfinity;
            Vector3 aimed = at;
            for (int i = 0; i < count; i++)
            {
                DMValuable item = Near[i].GetComponentInParent<DMValuable>();
                float distance = item != null ? (item.transform.position - aimed).sqrMagnitude : best;
                if (distance < best)
                {
                    best = distance;
                    nearest = item.NetworkObject;
                    at = item.transform.position;
                }
            }
            return nearest;
        }

        static NetworkObject Spawned(Collider hit)
        {
            NetworkObject found = hit.GetComponentInParent<NetworkObject>();
            // The rooms may hang under something of the network too: only what has a name of its own counts.
            bool named = found != null && found.IsSpawned && (found.TryGetComponent<DMValuable>(out _) || found.TryGetComponent<DMMonster>(out _)
                || found.TryGetComponent<DMDoll>(out _) || found.TryGetComponent<DMHidingSpot>(out _));
            return named ? found : null;
        }
    }
}
