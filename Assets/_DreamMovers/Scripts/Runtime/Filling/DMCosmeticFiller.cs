using System.Collections.Generic;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The wrapped cosmetic of a dream.</summary>
    public static class DMCosmeticFiller
    {
        /// <summary>A wrapped cosmetic on a spot nobody would see from the start; not one that is taken.</summary>
        public static void Place(PLGGenerator generator, List<PLGSpawnSlot> itemSlots, DMCosmeticPickup prefab, DMCosmetic cosmetic)
        {
            const float half = 0.15f;
            const int farEnough = 6;
            var free = new List<Vector3>();
            foreach (PLGSpawnSlot slot in itemSlots)
            {
                Vector3 spot = slot.Pose.position;
                if (Physics.CheckSphere(spot + Vector3.up * (half + 0.03f), half, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !DMFloorRoom.FindFloorBeside(ref spot))
                {
                    continue;
                }
                free.Add(spot);
            }
            if (free.Count == 0)
            {
                Debug.LogWarning($"[DreamMovers] no floor left for {cosmetic.displayName}");
                return;
            }
            // One of the farthest: there is a reason to look around.
            Vector3 start = generator.transform.position;
            free.Sort((a, b) => (b - start).sqrMagnitude.CompareTo((a - start).sqrMagnitude));
            Vector3 at = free[Random.Range(0, Mathf.Min(farEnough, free.Count))] + Vector3.up * half;
            DMCosmeticPickup pickup = Object.Instantiate(prefab, at, Quaternion.Euler(0f, Random.value * 360f, 0f));
            pickup.Wrap(cosmetic);
            pickup.NetworkObject.Spawn(true);
            Physics.SyncTransforms();
            Debug.Log($"[DreamMovers] {cosmetic.displayName} lies wrapped up at {at}");
        }
    }
}
