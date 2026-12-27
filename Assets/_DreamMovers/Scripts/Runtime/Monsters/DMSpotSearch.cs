using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Going through the spots of a <see cref="DMSearchPlanner"/> one after the other: it keeps count and time, the monster
    /// does the walking and looking. Knows no monster, so any brain can use it.
    /// </summary>
    public class DMSpotSearch
    {
        readonly DMSearchPlanner planner = new DMSearchPlanner();
        DMSearchSettings settings;
        /// <summary>When it reached the current spot (0 = still walking); the look-around runs from then.</summary>
        float arrivedAt;

        public int Index { get; private set; }
        public int Count => planner.Spots.Count;
        /// <summary>Where to walk to now.</summary>
        public Vector3 Spot => planner.Spots[Index];

        public void Clear()
        {
            planner.Clear();
            Index = 0;
            arrivedAt = 0f;
        }

        /// <summary>Picks the spots around point (start: the walkable place next to it), on along heading.</summary>
        public void Plan(DMSearchSettings search, Vector3 point, Vector3 start, Vector3 heading, int areaMask)
        {
            Clear();
            settings = search;
            planner.Plan(search, point, start, heading, areaMask);
        }

        /// <summary>Once a frame while searching.</summary>
        /// <param name="isThere">It stands at the spot, or can get no closer.</param>
        /// <param name="searchedFor">Seconds since the search began.</param>
        public DMSearchStep Step(bool isThere, float now, float searchedFor)
        {
            if (isThere && arrivedAt == 0f)
            {
                arrivedAt = now;
            }
            float lookFor = Index == 0 ? settings.firstSpotSeconds : settings.nextSpotSeconds;
            if (arrivedAt > 0f && now - arrivedAt > lookFor)
            {
                Index++;
                arrivedAt = 0f;
                return Index < Count ? DMSearchStep.Next : DMSearchStep.InVain;
            }
            // Spots that turn out to be out of reach: never wait on them forever.
            return searchedFor > settings.maxSeconds ? DMSearchStep.GaveUp : DMSearchStep.Stay;
        }
    }
}
