using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Server: whether a doll may take hold of something at a point. The request comes from a player's machine, so everything
    /// is asked again here: on the target, within reach, in plain view, and the doll is up and not hiding.
    /// </summary>
    public static class DMGrabReach
    {
        /// <summary>The player aimed at a slightly older world: some slack, but no grabbing across the map.</summary>
        const float Slack = 1.5f;

        public static bool Allows(DMDoll doll, DMGrabSettings settings, DMValuable target, Vector3 point)
        {
            if (target == null || !target.IsSpawned || target.IsExtracted || target.IsPocketed)
            {
                return false;
            }
            if (doll.IsHiding || doll.IsDowned)
            {
                return Reject(doll, "the doll is hiding or down");
            }
            if ((target is IDMHandTool || target.Grip != null) && target.NumHolders > 0)
            {
                // Somebody's hand is on it.
                return false;
            }
            Vector3 view = doll.EyePosition;
            float distance = Vector3.Distance(view, point);
            if (distance > settings.grabRange * Slack)
            {
                return Reject(doll, $"point {distance:0.00} m away");
            }
            // The point has to be on the item, so the item itself is within reach too.
            float toSurface = float.MaxValue;
            foreach (Collider part in target.GetComponentsInChildren<Collider>())
            {
                toSurface = Mathf.Min(toSurface, Vector3.Distance(part.ClosestPoint(point), point));
            }
            if (toSurface > settings.grabPointTolerance)
            {
                return Reject(doll, $"point {toSurface:0.00} m from {target.DisplayName}");
            }
            // And nothing solid (a wall, another item) between the eyes and that point.
            Vector3 past = point + (point - view).normalized * 0.05f;
            if (DMPhysics.Linecast(view, past, doll.transform, out RaycastHit hit) && !hit.collider.transform.IsChildOf(target.transform))
            {
                return Reject(doll, $"{hit.collider.name} is in the way");
            }
            return true;
        }

        static bool Reject(DMDoll doll, string why)
        {
            Debug.Log($"[DreamMovers] {doll.name}: grab rejected, {why}");
            return false;
        }
    }
}
