using System.Collections.Generic;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Where there is still room on the floor of a generated map.</summary>
    public static class DMFloorRoom
    {
        /// <summary>Bare floor a step away from here, with nothing in between.</summary>
        public static bool FindFloorBeside(ref Vector3 floor)
        {
            const float step = 1.3f;
            Vector3 above = floor + Vector3.up;
            for (int i = 0; i < 4; i++)
            {
                Vector3 beside = above + Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * step;
                if (!Physics.Linecast(above, beside, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && Physics.Raycast(beside, Vector3.down, out RaycastHit hit, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && Mathf.Abs(hit.point.y - floor.y) < 0.1f)
                {
                    floor = hit.point;
                    return true;
                }
            }
            return false;
        }

        /// <summary>Somewhere on the floor, lying on its side, clear of everything.</summary>
        public static bool TryFindRoomFor(List<PLGSpawnSlot> itemSlots, Bounds body, out Vector3 at, out Quaternion lying)
        {
            const int turns = 8;
            Vector3 half = body.extents + Vector3.one * 0.03f;
            foreach (PLGSpawnSlot slot in Mixed(itemSlots))
            {
                Vector3 floor = slot.Pose.position;
                for (int beside = 0; beside < 2; beside++)
                {
                    float first = Random.value * 360f;
                    for (int i = 0; i < turns; i++)
                    {
                        // Its long side is its own height: laid down it is as high as it is deep.
                        lying = Quaternion.Euler(0f, first + 360f * i / turns, 0f) * Quaternion.Euler(90f, 0f, 0f);
                        Vector3 middle = floor + Vector3.up * (half.z + 0.02f);
                        if (!Physics.CheckBox(middle, half, lying, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        {
                            at = middle - lying * body.center;
                            return true;
                        }
                    }
                    if (beside == 0 && !FindFloorBeside(ref floor))
                    {
                        break;
                    }
                }
            }
            at = default;
            lying = Quaternion.identity;
            return false;
        }

        /// <summary>Everything one sees of it, around its own origin. It must stand upright.</summary>
        public static Bounds BoundsOf(Transform thing)
        {
            Renderer[] parts = thing.GetComponentsInChildren<Renderer>();
            Bounds bounds = parts[0].bounds;
            foreach (Renderer part in parts)
            {
                bounds.Encapsulate(part.bounds);
            }
            bounds.center -= thing.position;
            return bounds;
        }

        static List<PLGSpawnSlot> Mixed(List<PLGSpawnSlot> slots)
        {
            var mixed = new List<PLGSpawnSlot>(slots);
            for (int i = mixed.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (mixed[i], mixed[j]) = (mixed[j], mixed[i]);
            }
            return mixed;
        }
    }
}
