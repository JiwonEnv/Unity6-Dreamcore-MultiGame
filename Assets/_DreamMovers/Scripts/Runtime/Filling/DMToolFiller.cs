using System.Collections.Generic;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Tools in the dream: beside the starts for what there is to do, and lying around in the rooms.</summary>
    public sealed class DMToolFiller
    {
        readonly PLGGenerator generator;
        readonly DMPlacedThings placed;

        public DMToolFiller(PLGGenerator generator, DMPlacedThings placed)
        {
            this.generator = generator;
            this.placed = placed;
        }

        /// <summary>In a row, each on a place of its own; for a bigger crew the first one once more.</summary>
        /// <param name="which">Only these of them; the others leave their place empty. Null: all.</param>
        public void BesideStarts(DMTaskTools needed, System.Predicate<NetworkObject> which = null)
        {
            bool more = needed.tools.Length > 0 && needed.oneMoreFrom > 0 && NetworkManager.Singleton.ConnectedClientsIds.Count >= needed.oneMoreFrom;
            for (int i = 0; i < needed.tools.Length + (more ? 1 : 0); i++)
            {
                NetworkObject prefab = needed.tools[i % needed.tools.Length];
                if (which != null && !which(prefab))
                {
                    continue;
                }
                Vector3 at = generator.transform.TransformPoint(needed.first + Vector3.forward * (i * needed.step));
                NetworkObject tool = Object.Instantiate(prefab, at, generator.transform.rotation);
                tool.Spawn(true);
                // A bucket is no thing to carry: it stays where it is.
                if (tool.TryGetComponent(out DMValuable item))
                {
                    placed.Add(item, at);
                }
            }
        }

        /// <summary>Tools lying around in any room (every item spot is in one, none where the dolls start).</summary>
        public void LyingAround(List<DMFoundTool> found, List<PLGSpawnSlot> itemSlots)
        {
            foreach (DMFoundTool tool in found)
            {
                for (int i = 0; i < tool.count && tool.prefab != null; i++)
                {
                    // A tool only knows its shape once it exists: made far below the map, then laid down.
                    NetworkObject lies = Object.Instantiate(tool.prefab, Vector3.down * 200f, Quaternion.identity);
                    if (!DMFloorRoom.TryFindRoomFor(itemSlots, DMFloorRoom.BoundsOf(lies.transform), out Vector3 at, out Quaternion lying))
                    {
                        Debug.LogWarning($"[DreamMovers] no floor left for {tool.prefab.name}");
                        Object.Destroy(lies.gameObject);
                        break;
                    }
                    lies.transform.SetPositionAndRotation(at, lying);
                    lies.Spawn(true);
                    placed.Add(lies.GetComponent<DMValuable>(), at);
                    Physics.SyncTransforms();
                    Debug.Log($"[DreamMovers] {tool.prefab.name} lies at {at}");
                }
            }
        }
    }
}
