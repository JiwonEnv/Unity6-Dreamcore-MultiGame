using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The butler looking through a place: it walks from spot to spot (<see cref="DMSpotSearch"/>) and looks around at
    /// each, then goes back to its patrol. After losing a doll, and when it is wary.
    /// </summary>
    public class DMButlerSpots
    {
        readonly DMButler butler;
        readonly DMSpotSearch search = new DMSpotSearch();

        public int Index => search.Index;
        public int Count => search.Count;

        public DMButlerSpots(DMButler butler) => this.butler = butler;

        public void Clear() => search.Clear();

        /// <summary>Picks the spots around point, on along heading, and walks to the first.</summary>
        public void Begin(Vector3 point, Vector3 heading, float speed)
        {
            search.Plan(butler.Profile.search, point, butler.ReachablePoint(point), heading, butler.AreaMask);
            butler.Gaze.Staring = null;
            butler.Go(search.Spot, speed);
        }

        /// <summary>One spot of the plan after the other: walk there, look around, on; then back to the patrol.</summary>
        public void LookThrough(float now)
        {
            bool isThere = butler.IsMoveDone();
            if (isThere)
            {
                butler.Gaze.Sweep(butler.transform.eulerAngles.y);
            }
            switch (search.Step(isThere, now, butler.StateAge))
            {
                case DMSearchStep.Next:
                    butler.Go(search.Spot, butler.Own.warySpeed);
                    break;
                case DMSearchStep.InVain:
                    butler.SearchedInVain();
                    break;
                case DMSearchStep.GaveUp:
                    butler.ResumePatrol();
                    break;
            }
        }
    }
}
