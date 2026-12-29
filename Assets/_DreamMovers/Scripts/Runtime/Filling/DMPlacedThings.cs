using System.Collections.Generic;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Every antique and tool the server put into the dream, with its place: what falls out of the map goes back there.</summary>
    public sealed class DMPlacedThings
    {
        readonly List<(DMValuable Item, Vector3 Home)> placed = new List<(DMValuable, Vector3)>();

        public void Add(DMValuable item, Vector3 home) => placed.Add((item, home));

        /// <summary>Now and then: the tasks may need what fell out of the map.</summary>
        public void BringBack()
        {
            const float lostBelow = 10f;
            foreach ((DMValuable item, Vector3 home) in placed)
            {
                if (item != null && item.IsSpawned && item.transform.position.y < home.y - lostBelow)
                {
                    Debug.LogWarning($"[DreamMovers] {item.DisplayName} fell out of the map and was put back");
                    item.Body.linearVelocity = Vector3.zero;
                    item.Body.angularVelocity = Vector3.zero;
                    item.Body.position = home;
                    item.transform.position = home;
                }
            }
        }
    }
}
