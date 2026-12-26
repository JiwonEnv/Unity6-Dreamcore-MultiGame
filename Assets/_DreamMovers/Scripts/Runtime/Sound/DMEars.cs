using UnityEngine;

namespace DreamMovers
{
    /// <summary>Where this player hears from, and whether a wall is in the way. Only for ears: no monster knows of it.</summary>
    public static class DMEars
    {
        /// <summary>A sound on the floor is not behind that floor.</summary>
        const float Lift = 0.3f;

        static readonly RaycastHit[] Hits = new RaycastHit[16];
        static AudioListener listener;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => listener = null;

        /// <summary>False when nobody listens (between two scenes).</summary>
        public static bool TryGetPosition(out Vector3 position)
        {
            if (listener == null || !listener.isActiveAndEnabled)
            {
                listener = Object.FindFirstObjectByType<AudioListener>();
            }
            position = listener != null ? listener.transform.position : Vector3.zero;
            return listener != null;
        }

        /// <summary>Items, dolls and monsters do not muffle, only what never moves.</summary>
        public static bool IsBehindWall(Vector3 from, LayerMask walls)
        {
            if (!TryGetPosition(out Vector3 ears))
            {
                return false;
            }
            from += Vector3.up * Lift;
            Vector3 way = ears - from;
            int count = Physics.RaycastNonAlloc(from, way.normalized, Hits, way.magnitude, walls, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (Hits[i].rigidbody == null && !(Hits[i].collider is CharacterController))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
