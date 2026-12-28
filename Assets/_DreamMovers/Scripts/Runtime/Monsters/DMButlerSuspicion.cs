using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The butler not sure yet: it half noticed something, stares, walks over to check (Suspicious), and when nearly sure or
    /// bothered twice by the same place looks through it (Wary). A full meter is a chase and up to <see cref="DMButler"/>.
    /// </summary>
    public class DMButlerSuspicion
    {
        readonly DMButler butler;
        readonly DMButlerSpots spots;
        /// <summary>Where it thinks the doll is.</summary>
        Vector3 point;
        /// <summary>Which way whatever was moved there went; zero when it is about a doll.</summary>
        Vector3 trail;
        /// <summary>How many times this place has bothered it.</summary>
        int times;
        Vector3 investigateGoal;
        bool investigating;
        /// <summary>When it got to where it is checking (0 = still walking).</summary>
        float arrivedAt;
        /// <summary>Wary, and it had the doll in view the last time it looked.</summary>
        bool watching;

        /// <summary>The doll it thinks it saw; null when calm.</summary>
        public DMDoll Suspect { get; private set; }

        public DMButlerSuspicion(DMButler butler, DMButlerSpots spots)
        {
            this.butler = butler;
            this.spots = spots;
        }

        public void Forget() => Suspect = null;

        /// <summary>It found nothing: whoever kept low got away with it.</summary>
        public void NoteSneaking()
        {
            if (Suspect != null && Suspect.IsSpawned && Suspect.IsCrouched)
            {
                DMLearning.Saw(DMTrick.Sneaking, point);
            }
        }

        /// <summary>Half noticed something: stop and stare at it first.</summary>
        public void Begin(DMDoll doll)
        {
            Suspect = doll;
            Stare(butler.Perception.LastKnown(doll), Vector3.zero);
            Debug.Log($"[DreamMovers] {butler.name}: thinks it saw something at {point} (time {times} here)");
        }

        /// <summary>Something lies where it did not lie before: someone was here, whoever that was.</summary>
        public void BeginTrace(Vector3 place, Vector3 way)
        {
            Suspect = null;
            Stare(place, way);
            Debug.Log($"[DreamMovers] {butler.name}: something was moved to {point} (time {times} here)");
        }

        void Stare(Vector3 at, Vector3 way)
        {
            point = at;
            trail = way;
            times = butler.Perception.Suspect(point);
            investigating = false;
            butler.Gaze.StopSweeping();
            arrivedAt = 0f;
            butler.StopMoving();
            butler.Gaze.Staring = point;
            butler.SetState(DMMonsterState.Suspicious);
        }

        /// <summary>Nearly sure: look through the place, quicker to notice.</summary>
        void BeginWary()
        {
            butler.SetState(DMMonsterState.Wary);
            watching = butler.Perception.Sees(Suspect);
            LookAround(point, Suspect != null ? butler.Perception.Heading(Suspect) : trail);
        }

        /// <summary>The one it was checking on is out of view and another doll is in it: that one, not an empty spot.</summary>
        void FollowWhoShows()
        {
            if (butler.Perception.Sees(Suspect))
            {
                return;
            }
            DMDoll other = butler.Perception.MostNoticedInView;
            if (other != null)
            {
                Suspect = other;
            }
        }

        /// <summary>
        /// Stare Seconds of looking that way (its eyes stay on whatever still shows), a slow walk over, a look around, and
        /// back to the patrol. The meter goes on meanwhile: near full, or at a place that bothered it before, it gets wary.
        /// </summary>
        public void ThinkSuspicious(float now)
        {
            FollowWhoShows();
            if (butler.Perception.Sees(Suspect))
            {
                point = butler.Perception.LastKnown(Suspect);
                butler.Gaze.Staring = point;
            }
            bool stared = butler.StateAge >= butler.Own.stareSeconds;
            if (butler.Perception.Suspicion >= butler.Profile.awareness.alertAt || (stared && times > 1))
            {
                BeginWary();
                return;
            }
            if (!stared)
            {
                return;
            }
            if (butler.StateAge > butler.Own.investigateMaxSeconds)
            {
                butler.ResumePatrol();
                return;
            }
            if (!investigating || ((investigateGoal - point).sqrMagnitude > 0.5f && now - butler.LastRepathTime > 0.4f))
            {
                investigating = true;
                investigateGoal = point;
                butler.LastRepathTime = now;
                arrivedAt = 0f;
                butler.Go(butler.ReachablePoint(point), butler.Own.investigateSpeed);
                return;
            }
            if (!butler.IsMoveDone())
            {
                return;
            }
            if (arrivedAt == 0f)
            {
                arrivedAt = now;
            }
            if (!butler.Perception.Sees(Suspect))
            {
                butler.Gaze.Staring = null;
                butler.Gaze.Sweep(butler.transform.eulerAngles.y);
            }
            if (now - arrivedAt > butler.Own.investigateSeconds)
            {
                Debug.Log($"[DreamMovers] {butler.name}: must have been nothing");
                NoteSneaking();
                butler.ResumePatrol();
            }
        }

        /// <summary>Walks up to whoever it half sees; as soon as that is gone, looks through the spots around.</summary>
        public void ThinkWary(float now)
        {
            FollowWhoShows();
            bool sees = butler.Perception.Sees(Suspect);
            if (sees)
            {
                point = butler.Perception.LastKnown(Suspect);
                butler.Gaze.Staring = point;
                if (now - butler.LastRepathTime > 0.4f)
                {
                    butler.LastRepathTime = now;
                    butler.Go(butler.ReachablePoint(point), butler.Own.warySpeed);
                }
                if (butler.StateAge > butler.Profile.search.maxSeconds)
                {
                    butler.ResumePatrol();
                }
            }
            else
            {
                if (watching)
                {
                    LookAround(point, Suspect != null ? butler.Perception.Heading(Suspect) : Vector3.zero);
                }
                spots.LookThrough(now);
            }
            watching = sees;
        }

        void LookAround(Vector3 around, Vector3 heading) => spots.Begin(around, butler.DirectionOf(heading), Suspect != null ? butler.Perception.SecondsUnseen(Suspect) : 0f, butler.Own.warySpeed);
    }
}
