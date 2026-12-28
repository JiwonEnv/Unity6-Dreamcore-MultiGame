using UnityEngine;

namespace DreamMovers
{
    /// <summary>The butler opening a wardrobe it watched the chased doll climb into.</summary>
    public class DMButlerWardrobe
    {
        readonly DMButler butler;
        DMDoll inside;
        Vector3 standAt;
        /// <summary>When it stood in front of the doors (0 = still walking).</summary>
        float arrivedAt;
        float startedAt;

        /// <summary>The wardrobe it is going to (or standing at); null when it is after nothing of the kind.</summary>
        public DMHidingSpot Spot { get; private set; }

        public DMButlerWardrobe(DMButler butler) => this.butler = butler;

        /// <summary>It only looks inside: nobody was seen climbing in.</summary>
        bool guessing;

        public void Stop()
        {
            Spot = null;
            inside = null;
        }

        /// <summary>Saw the chased doll climb into a wardrobe: go and open it.</summary>
        public void Begin(DMHidingSpot spot, DMDoll doll)
        {
            Debug.Log($"[DreamMovers] {butler.name}: saw {doll.name} climb into {spot.name}, going to open it");
            guessing = false;
            inside = doll;
            butler.SetState(DMMonsterState.Search);
            GoTo(spot, butler.Own.chaseSpeed);
        }

        /// <summary>
        /// Lost someone, and the players hide in wardrobes a lot: go and look into the one near here they have used most.
        /// It takes its time, and whoever is inside may slip out before. False when there is none.
        /// </summary>
        public bool TryGuess(Vector3 around, float within)
        {
            DMHidingSpot best = null;
            float bestScore = float.MinValue;
            foreach (DMHidingSpot spot in DMHidingSpot.All)
            {
                float distance = Vector3.Distance(spot.transform.position, around);
                if (distance > within)
                {
                    continue;
                }
                // The favorite first; the nearest of those they like the same.
                float score = DMLearning.TimesAt(DMTrick.Hiding, spot.transform.position, 0.5f) - distance / (within + 1f);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = spot;
                }
            }
            if (best == null)
            {
                return false;
            }
            Debug.Log($"[DreamMovers] {butler.name}: knows about wardrobes, looking into {best.name}");
            guessing = true;
            butler.Gaze.Staring = null;
            butler.SetState(DMMonsterState.Search);
            GoTo(best, butler.Own.warySpeed);
            return true;
        }

        void GoTo(DMHidingSpot spot, float speed)
        {
            Spot = spot;
            arrivedAt = 0f;
            startedAt = Time.time;
            // Far enough back that the doors' exit spots (up to 1 m out) are free for whoever it pulls out, and out of
            // its own reach of them: pulled out, a doll gets a head start, not a grab.
            standAt = butler.ReachablePoint(spot.transform.TransformPoint(new Vector3(0f, 0f, spot.Size.z * 0.5f + 2.2f)));
            butler.Go(standAt, speed, true);
        }

        /// <summary>
        /// At a wardrobe it saw the chased doll climb into: walk up, stand facing the doors for Inspect Seconds, then
        /// open them. Whoever it came for is put out in front (spotted: the chase and the bell start again); if they
        /// already left, or the doors cannot open, it gives up.
        /// </summary>
        public void Think(float now)
        {
            if (Spot == null || !Spot.IsSpawned || Time.time - startedAt > butler.Profile.search.maxSeconds)
            {
                butler.ResumePatrol();
                return;
            }
            if (!butler.IsMoveDone())
            {
                return;
            }
            Vector3 off = butler.transform.position - standAt;
            off.y = 0f;
            if (off.magnitude > 0.8f)
            {
                // The way there failed or ended short: it does not open doors from across the room.
                Debug.Log($"[DreamMovers] {butler.name}: could not get to {Spot.name}, giving up");
                butler.ResumePatrol();
                return;
            }
            if (arrivedAt == 0f)
            {
                arrivedAt = now;
            }
            butler.Gaze.Staring = Spot.transform.position;
            if (now - arrivedAt < butler.Own.inspectSeconds)
            {
                return;
            }
            DMHidingSpot spot = Spot;
            DMDoll doll = guessing ? spot.AnyoneInside : inside;
            Stop();
            if (doll == null || !doll.IsSpawned || doll.HidingSpot != spot || !spot.Leave(doll))
            {
                Debug.Log($"[DreamMovers] {butler.name}: nobody to pull out of {spot.name}, giving up");
                if (spot.AnyoneInside == null)
                {
                    spot.ServerLookInside();
                }
                butler.ResumePatrol();
                return;
            }
            Debug.Log($"[DreamMovers] {butler.name}: opened {spot.name} and found {doll.name}");
            doll.ServerTellOwner(DMText.Key("집사가 서랍장 문을 열었다!"));
            butler.BeginChase(doll, DMCaughtWhy.SeenHiding);
        }
    }
}
