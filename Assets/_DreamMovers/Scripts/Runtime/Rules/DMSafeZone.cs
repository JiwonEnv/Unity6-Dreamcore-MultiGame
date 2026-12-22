using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A room monsters never enter (GDD 6.2, the entrance hall). Its floor becomes its own kind of navmesh, which monsters
    /// may not walk on, so their paths end at the door; a doll inside is neither seen nor caught, and sounds from inside
    /// do not call them. Put it under the level generator, whose navmesh reads it.
    /// </summary>
    [RequireComponent(typeof(NavMeshModifierVolume))]
    public class DMSafeZone : MonoBehaviour
    {
        /// <summary>The "SafeZone" row in Project Settings > AI Navigation > Areas.</summary>
        public const string AreaName = "SafeZone";

        static readonly List<DMSafeZone> All = new List<DMSafeZone>();

        NavMeshModifierVolume volume;

        void Awake() => volume = GetComponent<NavMeshModifierVolume>();

        void OnEnable() => All.Add(this);

        void OnDisable() => All.Remove(this);

        /// <summary>Navmesh areas a monster may use: everything but safe zones.</summary>
        public static int MonsterAreaMask
        {
            get
            {
                int area = UnityEngine.AI.NavMesh.GetAreaFromName(AreaName);
                return area < 0 ? UnityEngine.AI.NavMesh.AllAreas : UnityEngine.AI.NavMesh.AllAreas & ~(1 << area);
            }
        }

        public static bool Contains(Vector3 point)
        {
            for (int i = 0; i < All.Count; i++)
            {
                NavMeshModifierVolume box = All[i].volume;
                Vector3 local = box.transform.InverseTransformPoint(point) - box.center;
                if (Mathf.Abs(local.x) <= box.size.x * 0.5f && Mathf.Abs(local.y) <= box.size.y * 0.5f && Mathf.Abs(local.z) <= box.size.z * 0.5f)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
