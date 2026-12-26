using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The butler looking through a place: it walks from spot to spot (picked by <see cref="DMSearchPlanner"/>) and looks
    /// around at each, then goes back to its patrol. After losing a doll, and when it is wary.
    /// </summary>
    public class DMButlerSpots
    {
        readonly DMButler butler;
        readonly DMSearchPlanner planner = new DMSearchPlanner();
        /// <summary>When it reached the current spot (0 = still walking); the look-around runs from then.</summary>
        float arrivedAt;

        public int Index { get; private set; }
        public int Count => planner.Spots.Count;

        public DMButlerSpots(DMButler butler) => this.butler = butler;

        public void Clear()
        {
            planner.Clear();
            Index = 0;
            arrivedAt = 0f;
        }

        /// <summary>Picks the spots around point, on along heading, and walks to the first.</summary>
        public void Begin(Vector3 point, Vector3 heading, float speed)
        {
            planner.Plan(butler.Profile.search, point, butler.ReachablePoint(point), heading, butler.AreaMask);
            Index = 0;
            arrivedAt = 0f;
            butler.Gaze.Staring = null;
            butler.Go(planner.Spots[0], speed);
        }

        /// <summary>One spot of the plan after the other: walk there, look around, on; then back to the patrol.</summary>
        public void LookThrough(float now)
        {
            if (butler.IsMoveDone())
            {
                if (arrivedAt == 0f)
                {
                    arrivedAt = now;
                }
                butler.Gaze.Sweep(butler.transform.eulerAngles.y);
            }
            float lookFor = Index == 0 ? butler.Profile.search.firstSpotSeconds : butler.Profile.search.nextSpotSeconds;
            if (arrivedAt > 0f && now - arrivedAt > lookFor)
            {
                Index++;
                arrivedAt = 0f;
                if (Index < Count)
                {
                    butler.Go(planner.Spots[Index], butler.Own.warySpeed);
                }
                else
                {
                    butler.SearchedInVain();
                }
            }
            // Spots that turn out to be out of reach: never wait on them forever.
            else if (butler.StateAge > butler.Profile.search.maxSeconds)
            {
                butler.ResumePatrol();
            }
        }
    }
}
