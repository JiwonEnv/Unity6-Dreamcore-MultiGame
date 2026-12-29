using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The butler's round while it is calm: from point to point with a pause at each, and now and then where it keeps losing them.</summary>
    public class DMButlerPatrol
    {
        readonly DMButler butler;
        readonly DMButlerDirector director;
        readonly List<Vector3> points;
        int index;
        /// <summary>When it goes on from the point it stands at (0 = still walking there).</summary>
        float pauseUntil;
        /// <summary>When it next looks in where it keeps losing them.</summary>
        float nextVisit;

        /// <param name="points">The loop in world space; one point or none: it stays about there.</param>
        public DMButlerPatrol(DMButler butler, DMButlerDirector director, List<Vector3> points)
        {
            this.butler = butler;
            this.director = director;
            this.points = points;
        }

        /// <summary>On with the loop from the nearest point rather than walking back across the house (unless the director picks).</summary>
        public void Resume()
        {
            if (points.Count == 0)
            {
                return;
            }
            float best = float.MaxValue;
            for (int i = 0; i < points.Count; ++i)
            {
                float d = (points[i] - butler.transform.position).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    index = i;
                }
            }
            pauseUntil = 0f;
            GoToward(index);
        }

        /// <summary>Every frame of its round.</summary>
        public void Think(float now)
        {
            if (points.Count < 2 || !butler.IsMoveDone())
            {
                return;
            }
            if (pauseUntil == 0f)
            {
                pauseUntil = now + butler.Own.pausePerPoint;
            }
            else if (now >= pauseUntil)
            {
                pauseUntil = 0f;
                if (butler.OnBreather || !VisitsWhereItLost(now))
                {
                    GoToward((index + 1) % points.Count);
                }
            }
        }

        void GoToward(int planned)
        {
            index = director.NextPoint(points, planned, butler.name);
            butler.Go(points[index], butler.Own.patrolSpeed);
        }

        /// <summary>Between two points it now and then looks in where it keeps losing them.</summary>
        bool VisitsWhereItLost(float now)
        {
            if (now < nextVisit || !DMLearning.TryGetFavorite(DMTrick.Losing, out Vector3 place))
            {
                return false;
            }
            nextVisit = now + DMLearning.Amount(DMTrick.Losing, 0f);
            butler.Go(butler.ReachablePoint(place), butler.Own.patrolSpeed);
            return true;
        }
    }
}
