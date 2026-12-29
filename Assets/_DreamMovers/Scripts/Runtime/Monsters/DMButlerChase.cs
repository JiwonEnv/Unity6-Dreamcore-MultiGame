using UnityEngine;

namespace DreamMovers
{
    /// <summary>The butler running after one doll: whom, when it turns to another, and when it has lost them or cannot get there.</summary>
    public class DMButlerChase
    {
        readonly DMButler butler;
        float since;
        /// <summary>When it started standing still without being able to catch (0 = moving or catching).</summary>
        float stallSince;

        public DMButlerChase(DMButler butler) => this.butler = butler;

        /// <summary>The doll it is after; null when it is after nobody.</summary>
        public DMDoll Target { get; private set; }
        /// <summary>What gave them away.</summary>
        public DMCaughtWhy Why { get; private set; }

        /// <param name="why">What gave it away, when that is not how it looked just now.</param>
        public void Begin(DMDoll doll, DMCaughtWhy why)
        {
            Target = doll;
            since = Time.time;
            stallSince = 0f;
            Why = why != DMCaughtWhy.Unknown ? why : doll.TryGetComponent(out DMDollExposure exposure) ? exposure.WhySeen : DMCaughtWhy.Seen;
        }

        public void Stop() => Target = null;

        /// <summary>
        /// Nobody can lead it around while the others work under its nose: after a moment with one doll it turns to another in
        /// plain view that is much nearer. Null: it stays with the one it is after.
        /// </summary>
        public DMDoll SomeoneMuchNearer(float now)
        {
            DMAwarenessSettings awareness = butler.Profile.awareness;
            if (awareness.switchNearerShare <= 0f || Target == null || now - since < awareness.switchAfterSeconds || butler.IsReaching)
            {
                return null;
            }
            Vector3 here = butler.transform.position;
            float away = Vector3.Distance(butler.Perception.LastKnown(Target), here);
            return butler.Perception.SpottedNearerThan(Target, here, away * awareness.switchNearerShare);
        }

        /// <summary>Every frame of the chase.</summary>
        public void Think(float now)
        {
            DMDoll chased = Target;
            DMPerception perception = butler.Perception;
            if (chased == null || !chased.IsSpawned || chased.IsDowned)
            {
                butler.ResumePatrol();
                return;
            }
            float unseen = perception.SecondsUnseen(chased);
            if (chased.IsHiding && unseen < 1f && chased.HidingSpot != null)
            {
                // It watched them climb in: a wardrobe is no hiding place from someone who saw you get in.
                butler.Inspect(chased.HidingSpot, chased);
                return;
            }
            // Where they are and which way they are going is kept up by the butler's looking around.
            Vector3 lastKnown = perception.LastKnown(chased);
            float patience = butler.Profile.awareness.loseSightSeconds;
            if (unseen > patience)
            {
                // Lost them: check where they were last seen, then give up.
                DMLearning.Saw(DMTrick.Losing, lastKnown);
                butler.BeginSearch(lastKnown, perception.Heading(chased), false, unseen);
                return;
            }
            // Out of sight it runs on the way they were going for a moment, not to the exact spot they vanished.
            Vector3 believed = lastKnown + (perception.Sees(chased) ? Vector3.zero : perception.Heading(chased) * Mathf.Min(unseen, 1f));
            butler.Gaze.Staring = believed;
            // Standing still without being able to catch them: there is no way to them (under a desk, behind
            // something it cannot walk through). Waiting would last forever, so search instead.
            Vector3 flatVelocity = butler.Velocity;
            flatVelocity.y = 0f;
            bool stalled = flatVelocity.magnitude < 0.2f && !butler.Reaches(chased);
            stallSince = stalled ? (stallSince == 0f ? now : stallSince) : 0f;
            if (stalled && now - stallSince > patience)
            {
                butler.BeginSearch(lastKnown, Vector3.zero, true);
                return;
            }
            if (now - butler.LastRepathTime > 0.4f)
            {
                butler.LastRepathTime = now;
                // Toward where it can actually stand: next to them if they are in view, else the last place it saw them.
                butler.Go(butler.ReachablePoint(believed), butler.Own.chaseSpeed, true);
            }
            butler.CallOthers(false);
        }
    }
}
