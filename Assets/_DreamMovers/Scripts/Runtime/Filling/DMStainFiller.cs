using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The dream's stains.</summary>
    public sealed class DMStainFiller
    {
        readonly DMDreamGround ground;
        readonly NetworkObject fieldPrefab;

        public DMStainFiller(DMDreamGround ground, NetworkObject fieldPrefab)
        {
            this.ground = ground;
            this.fieldPrefab = fieldPrefab;
        }

        /// <summary>No stains until fear bursts somewhere.</summary>
        public void Empty() => Object.Instantiate(fieldPrefab, ground.transform.position, ground.transform.rotation).Spawn(true);

        /// <summary>Stains on the spots the antiques left free and beside the others.</summary>
        public void Fill(List<DMSpot> spots, int usedSpots)
        {
            NetworkObject field = Object.Instantiate(fieldPrefab, ground.transform.position, ground.transform.rotation);
            for (int i = 0; i < spots.Count; i++)
            {
                Vector3 floor = spots[i].Pose.position;
                if (i < usedSpots && !DMFloorRoom.FindFloorBeside(ref floor))
                {
                    continue;
                }
                var point = new GameObject("StainSpot").AddComponent<DMStainSpawnPoint>();
                point.transform.SetParent(field.transform, false);
                point.transform.SetPositionAndRotation(floor + Vector3.up, Quaternion.identity);
            }
            field.Spawn(true);
            field.GetComponent<DMStainField>().ServerSpawnRandom(NetworkManager.Singleton.ConnectedClientsIds.Count);
        }
    }
}
