using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The butler looking through a place, after losing a doll and when it is wary: from spot to spot, looking around at
    /// each, then back to its patrol. The first spot is where it last saw something. The others are where it thinks the
    /// doll may be by now (<see cref="DMWhereabouts"/>), or, with that turned off, set ones around the first
    /// (<see cref="DMSpotSearch"/>). When something half shows meanwhile, it stops, looks again and walks up to it.
    /// </summary>
    public class DMButlerSpots
    {
        readonly DMButler butler;
        readonly DMSpotSearch search = new DMSpotSearch();
        /// <summary>When it reached the spot it looks around at now (0 = still walking).</summary>
        float arrivedAt;
        bool guesses;
        /// <summary>What half showed while it was looking around, where, since when and until when; null: nothing did.</summary>
        DMDoll glimpsed;
        Vector3 glimpsedAt;
        float glimpsedSince;
        float glimpsedLast;

        /// <summary>What it thinks of the places around (pictures and tests).</summary>
        public DMWhereabouts Whereabouts { get; } = new DMWhereabouts();

        /// <summary>Which spot it is at, and how many it looks at, at most.</summary>
        public int Index { get; private set; }
        public int Count { get; private set; }

        public DMButlerSpots(DMButler butler) => this.butler = butler;

        public void Clear()
        {
            search.Clear();
            Whereabouts.Clear();
            Index = Count = 0;
            glimpsed = null;
        }

        /// <summary>Goes to point first.</summary>
        /// <param name="heading">Which way the doll was going then.</param>
        /// <param name="unseenFor">How long ago that is (s).</param>
        public void Begin(Vector3 point, Vector3 heading, float unseenFor, float speed)
        {
            Clear();
            DMSearchSettings settings = butler.Profile.search;
            Vector3 start = butler.ReachablePoint(point);
            guesses = settings.guesses && butler.Sight != null;
            arrivedAt = 0f;
            if (guesses)
            {
                Whereabouts.Begin(settings, start, heading, unseenFor, butler.AreaMask);
                Count = settings.guessLooks;
            }
            else
            {
                search.Plan(settings, point, start, heading, butler.AreaMask);
                Count = search.Count;
            }
            butler.Gaze.Staring = null;
            butler.Go(start, speed);
        }

        /// <summary>Once a frame: walk there, look around, on; then back to the patrol.</summary>
        public void LookThrough(float now)
        {
            if (LooksAgain(now))
            {
                return;
            }
            bool isThere = butler.IsMoveDone();
            if (isThere)
            {
                butler.Gaze.Sweep(butler.transform.eulerAngles.y);
            }
            switch (guesses ? Guess(isThere, now) : search.Step(isThere, now, butler.StateAge))
            {
                case DMSearchStep.Next:
                    Index = guesses ? Index + 1 : search.Index;
                    butler.Go(guesses ? goal : search.Spot, butler.Own.warySpeed);
                    break;
                case DMSearchStep.InVain:
                    butler.SearchedInVain();
                    break;
                case DMSearchStep.GaveUp:
                    butler.ResumePatrol();
                    break;
            }
        }

        /// <summary>Something half shows: stop and stare, walk up to it while it still shows, and look through the place where it went.</summary>
        bool LooksAgain(float now)
        {
            float pause = butler.Profile.search.lookAgainSeconds;
            if (pause <= 0f)
            {
                return false;
            }
            if (glimpsed == null)
            {
                DMDoll shows = butler.Perception.MostNoticedInView;
                if (shows == null || butler.Perception.SuspicionOf(shows) < butler.Profile.awareness.suspiciousAt)
                {
                    return false;
                }
                glimpsed = shows;
                glimpsedSince = now;
                butler.Gaze.StopSweeping();
                butler.StopMoving();
            }
            if (butler.Perception.Sees(glimpsed))
            {
                glimpsedLast = now;
                glimpsedAt = butler.Perception.LastKnown(glimpsed);
                butler.Gaze.Staring = glimpsedAt;
                if (now - glimpsedSince >= pause && now - butler.LastRepathTime > 0.4f)
                {
                    butler.LastRepathTime = now;
                    butler.Go(butler.ReachablePoint(glimpsedAt), butler.Own.warySpeed);
                }
            }
            else if (now - glimpsedLast >= pause)
            {
                Vector3 heading = butler.Perception.Heading(glimpsed);
                Begin(glimpsedAt, butler.DirectionOf(heading), now - glimpsedLast, butler.Own.warySpeed);
            }
            return true;
        }

        Vector3 goal;

        DMSearchStep Guess(bool isThere, float now)
        {
            DMSearchSettings settings = butler.Profile.search;
            Whereabouts.Look(butler.Sight, butler.LookDirection, Time.deltaTime);
            if (DMPerception.ShowSenses)
            {
                Whereabouts.Draw(0.05f);
            }
            if (isThere && arrivedAt == 0f)
            {
                arrivedAt = now;
            }
            bool lookedAround = arrivedAt > 0f && now - arrivedAt > (Index == 0 ? settings.firstSpotSeconds : settings.nextSpotSeconds);
            // From the door it already saw that nobody is there: no need to walk up to it.
            bool ruledOut = Index > 0 && arrivedAt == 0f && Whereabouts.IsGoalRuledOut;
            bool isOver = butler.StateAge > settings.maxSeconds;
            if (!lookedAround && !ruledOut && !isOver)
            {
                return DMSearchStep.Stay;
            }
            arrivedAt = 0f;
            // One only seen through on the way is not one looked around at.
            Index -= ruledOut ? 1 : 0;
            return !isOver && Index + 1 < Count && Whereabouts.TryNext(butler.transform.position, out goal) ? DMSearchStep.Next : DMSearchStep.InVain;
        }
    }
}
