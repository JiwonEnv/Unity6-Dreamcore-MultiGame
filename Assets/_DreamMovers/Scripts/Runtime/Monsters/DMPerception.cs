using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A monster's notepad: for every doll its own meter (0 nothing, 1 spotted), where it was last seen and which way it was
    /// going. Half noticing one doll does not help it spot another. It also remembers for a while where it got suspicious,
    /// and is quicker there the next time. It looks at a fixed interval, not every frame, and each monster at another
    /// moment; the meter moves smoothly in between, so frame rate changes nothing. Senses report, this remembers, the
    /// brain decides. Server only.
    /// </summary>
    public class DMPerception
    {
        const float HeadingSampleSeconds = 0.25f;

        class Memory
        {
            /// <summary>0..1.</summary>
            public float Noticed;
            /// <summary>Meter per second since the last look (0: not noticing).</summary>
            public float Rising;
            public bool InSight;
            public Vector3 LastKnown;
            public Vector3 Heading;
            public float SeenAt = -100f;
            public Vector3 SampleAt;
            public float SampleTime = -100f;
        }

        class SuspectSpot
        {
            public Vector3 Position;
            public int Times;
            public float Since;
        }

        /// <summary>-dmshowsenses: the shape of its sight, a line to every part it looks for and its meter (scene view, server only).</summary>
        public static readonly bool ShowSenses = DMArgs.Has("dmshowsenses");

        readonly DMAwarenessSettings settings;
        readonly Dictionary<DMDoll, Memory> memories = new Dictionary<DMDoll, Memory>();
        readonly List<DMDoll> gone = new List<DMDoll>();
        readonly List<SuspectSpot> suspectSpots = new List<SuspectSpot>();

        /// <summary>
        /// A spot it gave up on because it could see a doll there but not reach it (under furniture, behind a barrier).
        /// Dolls on that spot are left alone for a while (or until nobody is there any more), so it does not loop chase,
        /// bell, give up; after that it looks again (GDD 4.8). It is about the place, not about who is there.
        /// </summary>
        Vector3 unreachableSpot;
        bool hasUnreachableSpot;
        float unreachableSince;
        float untilLook;

        public DMPerception(DMAwarenessSettings settings)
        {
            this.settings = settings;
            // Monsters do not all look in the same frame.
            untilLook = Random.value * settings.lookInterval;
        }

        /// <summary>0..1, how close the most noticed doll is to being spotted.</summary>
        public float Suspicion
        {
            get
            {
                DMDoll most = MostNoticed;
                return most != null ? Mathf.Clamp01(memories[most].Noticed) : 0f;
            }
        }

        /// <summary>The doll it is closest to spotting, or null.</summary>
        public DMDoll MostNoticed => Most(false);

        /// <summary>The same among the dolls in view at the last look, or null.</summary>
        public DMDoll MostNoticedInView => Most(true);

        DMDoll Most(bool inView)
        {
            DMDoll best = null;
            float most = 0f;
            foreach (KeyValuePair<DMDoll, Memory> entry in memories)
            {
                if (entry.Key != null && entry.Value.Noticed > most && (!inView || entry.Value.InSight))
                {
                    most = entry.Value.Noticed;
                    best = entry.Key;
                }
            }
            return best;
        }

        /// <summary>How many dolls it remembers anything about (tests).</summary>
        public int Count => memories.Count;

        /// <summary>0..1 for this doll alone.</summary>
        public float SuspicionOf(DMDoll doll) => memories.TryGetValue(doll, out Memory memory) ? Mathf.Clamp01(memory.Noticed) : 0f;

        /// <summary>At the last look any part of it was in view.</summary>
        public bool Sees(DMDoll doll) => doll != null && memories.TryGetValue(doll, out Memory memory) && memory.InSight;

        /// <summary>
        /// Every frame: looks around when it is time to, moves every doll's meter and returns the doll that is spotted now,
        /// if any. alertness: 1 is an ordinary day, less is slower, more is quicker. staring: it stopped to make out what it half
        /// saw, which gives whoever is not right in front of it a moment to hide.
        /// </summary>
        public DMDoll Look(DMSightSense sight, Vector3 look, float alertness, float deltaTime, bool staring = false)
        {
            untilLook -= deltaTime;
            if (untilLook <= 0f)
            {
                // Keeps to its own beat; after a long frame it looks once, not several times.
                untilLook = Mathf.Max(untilLook + settings.lookInterval, 0f);
                LookAround(sight, look, alertness, staring);
            }
            DMDoll spotted = null;
            float most = 0f;
            float nearest = float.MaxValue;
            foreach (KeyValuePair<DMDoll, Memory> entry in memories)
            {
                Memory memory = entry.Value;
                if (memory.Rising > 0f)
                {
                    memory.Noticed += memory.Rising * deltaTime;
                }
                else if (Time.time - memory.SeenAt >= settings.forgetDelay)
                {
                    memory.Noticed = Mathf.Max(0f, memory.Noticed - settings.forgetPerSecond * deltaTime);
                }
                if (memory.Noticed < 1f || memory.Rising <= 0f || entry.Key == null)
                {
                    memory.Noticed = Mathf.Min(memory.Noticed, 1f);
                    continue;
                }
                // Two at once: the one it noticed most; if the same, the nearer one.
                float distance = (memory.LastKnown - sight.transform.position).sqrMagnitude;
                if (memory.Noticed > most || (memory.Noticed == most && distance < nearest))
                {
                    spotted = entry.Key;
                    most = memory.Noticed;
                    nearest = distance;
                }
            }
            if (spotted != null)
            {
                foreach (Memory memory in memories.Values)
                {
                    memory.Noticed = Mathf.Min(memory.Noticed, 1f);
                }
            }
            return spotted;
        }

        void LookAround(DMSightSense sight, Vector3 look, float alertness, bool staring)
        {
            ForgetTheGone();
            for (int i = suspectSpots.Count - 1; i >= 0; --i)
            {
                if (Time.time - suspectSpots[i].Since > settings.suspectMemorySeconds)
                {
                    suspectSpots.RemoveAt(i);
                }
            }
            if (hasUnreachableSpot && Time.time - unreachableSince >= settings.unreachableSeconds)
            {
                // Long enough: whoever is still there (or came there since) is seen again.
                hasUnreachableSpot = false;
            }
            bool anyoneOnSpot = false;
            foreach (DMDoll doll in DMDoll.All)
            {
                // Still at the spot it gave up on: it already knows it cannot get there.
                bool leftAlone = hasUnreachableSpot && IsOnUnreachableSpot(doll);
                anyoneOnSpot |= leftAlone;
                DMSightSense.Glimpse glimpse = leftAlone ? default : sight.LookAt(doll, look);
                if (!glimpse.AnyPart)
                {
                    if (memories.TryGetValue(doll, out Memory unseen))
                    {
                        unseen.InSight = false;
                        unseen.Rising = 0f;
                    }
                    continue;
                }
                Memory memory = Of(doll);
                memory.InSight = true;
                float patience = staring && glimpse.Distance > settings.stareNearMetres ? settings.stareNotice : 1f;
                memory.Rising = glimpse.Rate > 0f
                    ? glimpse.Rate * doll.SpotScale * alertness * patience * DMStrength.Notice * (1f + SuspectBonus(doll.transform.position)) / settings.spotSeconds
                    : 0f;
                KeepSeeing(doll, memory);
            }
            if (hasUnreachableSpot && !anyoneOnSpot)
            {
                // Everyone left the spot: back to normal.
                hasUnreachableSpot = false;
            }
            if (ShowSenses)
            {
                sight.Draw(look, Suspicion, Mathf.Max(settings.lookInterval, 0.02f));
            }
        }

        /// <summary>Remember where it is, and which way it is going.</summary>
        static void KeepSeeing(DMDoll doll, Memory memory)
        {
            Vector3 position = doll.transform.position;
            float sinceSample = Time.time - memory.SampleTime;
            if (Time.time - memory.SeenAt > 1f)
            {
                // Out of sight for a while: how it got here is not known.
                memory.Heading = Vector3.zero;
                memory.SampleAt = position;
                memory.SampleTime = Time.time;
            }
            else if (sinceSample > HeadingSampleSeconds)
            {
                Vector3 moved = position - memory.SampleAt;
                moved.y = 0f;
                memory.Heading = moved / sinceSample;
                memory.SampleAt = position;
                memory.SampleTime = Time.time;
            }
            memory.LastKnown = position;
            memory.SeenAt = Time.time;
        }

        /// <summary>The nearest doll it has fully noticed and sees now, other than this one and within so many metres; or null.</summary>
        public DMDoll SpottedNearerThan(DMDoll than, Vector3 from, float metres)
        {
            DMDoll nearest = null;
            foreach (KeyValuePair<DMDoll, Memory> entry in memories)
            {
                Memory memory = entry.Value;
                if (entry.Key == null || entry.Key == than || !memory.InSight || memory.Noticed < 1f || entry.Key.IsDowned)
                {
                    continue;
                }
                float away = Vector3.Distance(memory.LastKnown, from);
                if (away < metres)
                {
                    metres = away;
                    nearest = entry.Key;
                }
            }
            return nearest;
        }

        /// <summary>
        /// It knows for sure where this doll is now (just spotted, or pulled out of a wardrobe). Which way it was going is
        /// kept if it was watching it a moment ago.
        /// </summary>
        public void Found(DMDoll doll)
        {
            Memory memory = Of(doll);
            memory.Noticed = 1f;
            memory.InSight = true;
            KeepSeeing(doll, memory);
        }

        public Vector3 LastKnown(DMDoll doll) => Of(doll).LastKnown;

        /// <summary>Which way it was going when last seen (flat, m/s).</summary>
        public Vector3 Heading(DMDoll doll) => Of(doll).Heading;

        public float SecondsUnseen(DMDoll doll) => Time.time - Of(doll).SeenAt;

        /// <summary>Every meter back to nothing (a chase is over, or a search begins).</summary>
        public void Calm()
        {
            foreach (Memory memory in memories.Values)
            {
                memory.Noticed = 0f;
                memory.Rising = 0f;
            }
        }

        /// <summary>Something was there: remember the place. Returns how many times now, this one included.</summary>
        public int Suspect(Vector3 position)
        {
            SuspectSpot known = SpotAt(position);
            if (known == null)
            {
                known = new SuspectSpot();
                suspectSpots.Add(known);
            }
            known.Position = position;
            known.Since = Time.time;
            return ++known.Times;
        }

        /// <summary>0 at a place that never bothered it, more where it was suspicious lately.</summary>
        public float SuspectBonus(Vector3 position)
        {
            SuspectSpot known = SpotAt(position);
            return known == null ? 0f : Mathf.Min(known.Times * settings.suspectBonus, settings.maxSuspectBonus);
        }

        SuspectSpot SpotAt(Vector3 position)
        {
            foreach (SuspectSpot spot in suspectSpots)
            {
                if ((spot.Position - position).sqrMagnitude <= settings.suspectRadius * settings.suspectRadius
                    && Time.time - spot.Since <= settings.suspectMemorySeconds)
                {
                    return spot;
                }
            }
            return null;
        }

        /// <summary>There is no way to whoever is here: leave this place alone for a while.</summary>
        public void GiveUpOn(Vector3 spot)
        {
            unreachableSpot = spot;
            hasUnreachableSpot = true;
            unreachableSince = Time.time;
        }

        /// <summary>Tests: a fresh head, as if just spawned.</summary>
        public void Reset()
        {
            memories.Clear();
            suspectSpots.Clear();
            hasUnreachableSpot = false;
        }

        bool IsOnUnreachableSpot(DMDoll doll)
        {
            Vector3 flat = doll.transform.position - unreachableSpot;
            flat.y = 0f;
            return flat.magnitude < settings.unreachableRadius;
        }

        Memory Of(DMDoll doll)
        {
            if (!memories.TryGetValue(doll, out Memory memory))
            {
                memory = new Memory();
                memories.Add(doll, memory);
            }
            return memory;
        }

        /// <summary>Caught dolls and players who left: a new doll starts unnoticed.</summary>
        void ForgetTheGone()
        {
            gone.Clear();
            foreach (DMDoll doll in memories.Keys)
            {
                if (doll == null || !doll.IsSpawned)
                {
                    gone.Add(doll);
                }
            }
            foreach (DMDoll doll in gone)
            {
                memories.Remove(doll);
            }
        }
    }
}
