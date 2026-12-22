using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A monster's notepad: for every doll its own meter (how close it is to being spotted), where it was last seen and which
    /// way it was going. Half noticing one doll does not help it spot another. Senses report, this remembers, the brain
    /// decides. Server only.
    /// </summary>
    public class DMPerception
    {
        const float HeadingSampleSeconds = 0.25f;

        class Memory
        {
            /// <summary>Seconds' worth of plain sight so far (<see cref="DMAwarenessSettings.spotSeconds"/> is spotted).</summary>
            public float Noticed;
            public Vector3 LastKnown;
            public Vector3 Heading;
            public float SeenAt = -100f;
            public Vector3 SampleAt;
            public float SampleTime;
        }

        /// <summary>-dmshowsenses: a line to every doll it notices, yellow to red as the meter fills (scene view, server only).</summary>
        static readonly bool ShowSenses = DMArgs.Has("dmshowsenses");

        readonly DMAwarenessSettings settings;
        readonly Dictionary<DMDoll, Memory> memories = new Dictionary<DMDoll, Memory>();
        readonly List<DMDoll> gone = new List<DMDoll>();

        /// <summary>
        /// A spot it gave up on because it could see a doll there but not reach it (under furniture, behind a barrier).
        /// Dolls on that spot are left alone for a while (or until nobody is there any more), so it does not loop chase,
        /// bell, give up; after that it looks again (GDD 4.8). It is about the place, not about who is there.
        /// </summary>
        Vector3 unreachableSpot;
        bool hasUnreachableSpot;
        float unreachableSince;
        float sinceLook;
        float nextLookAfter;

        public DMPerception(DMAwarenessSettings settings)
        {
            this.settings = settings;
            // Monsters that look less often than every frame do not all look in the same one.
            nextLookAfter = Random.value * settings.lookInterval;
        }

        /// <summary>0..1, how close the most noticed doll is to being spotted.</summary>
        public float Suspicion
        {
            get
            {
                float most = 0f;
                foreach (Memory memory in memories.Values)
                {
                    most = Mathf.Max(most, memory.Noticed);
                }
                return Mathf.Clamp01(most / settings.spotSeconds);
            }
        }

        /// <summary>How many dolls it remembers anything about (tests).</summary>
        public int Count => memories.Count;

        /// <summary>0..1 for this doll alone (tests).</summary>
        public float SuspicionOf(DMDoll doll) => memories.TryGetValue(doll, out Memory memory) ? Mathf.Clamp01(memory.Noticed / settings.spotSeconds) : 0f;

        /// <summary>
        /// Looks around once: fills the meter of every doll in sight (about twice as fast up close), lets the others fade, and
        /// returns the doll that is spotted now, if any. alertness: 1 is awake, less is slower.
        /// </summary>
        public DMDoll Look(DMSightSense sight, Vector3 look, float alertness, float deltaTime)
        {
            sinceLook += deltaTime;
            if (sinceLook < nextLookAfter)
            {
                return null;
            }
            float passed = sinceLook;
            sinceLook = 0f;
            nextLookAfter = settings.lookInterval;
            ForgetTheGone();
            if (hasUnreachableSpot && Time.time - unreachableSince >= settings.unreachableSeconds)
            {
                // Long enough: whoever is still there (or came there since) is seen again.
                hasUnreachableSpot = false;
            }
            bool anyoneOnSpot = false;
            DMDoll spotted = null;
            float most = 0f;
            float nearest = float.MaxValue;
            float reach = sight.Settings.Reach;
            foreach (DMDoll doll in DMDoll.All)
            {
                // Still at the spot it gave up on: it already knows it cannot get there.
                bool leftAlone = hasUnreachableSpot && IsOnUnreachableSpot(doll);
                anyoneOnSpot |= leftAlone;
                float distance = 0f;
                float rate = leftAlone ? 0f : sight.RateOf(doll, look, out distance);
                if (rate <= 0f)
                {
                    if (memories.TryGetValue(doll, out Memory fading))
                    {
                        fading.Noticed = Mathf.Max(0f, fading.Noticed - passed * settings.forgetPerSecond);
                    }
                    continue;
                }
                Memory memory = Of(doll);
                memory.Noticed += passed * rate * (2f - Mathf.Min(distance, reach) / reach) * alertness * doll.SpotScale;
                if (ShowSenses)
                {
                    Debug.DrawLine(sight.EyePosition(look), doll.Center, Color.Lerp(Color.yellow, Color.red, memory.Noticed / settings.spotSeconds), settings.lookInterval);
                }
                if (memory.Noticed >= settings.spotSeconds && (memory.Noticed > most || (memory.Noticed == most && distance < nearest)))
                {
                    spotted = doll;
                    most = memory.Noticed;
                    nearest = distance;
                }
            }
            if (hasUnreachableSpot && !anyoneOnSpot)
            {
                // Everyone left the spot: back to normal.
                hasUnreachableSpot = false;
            }
            return spotted;
        }

        /// <summary>It knows for sure where this doll is now (just spotted, or pulled out of a wardrobe); which way it goes is not known yet.</summary>
        public void Found(DMDoll doll)
        {
            Memory memory = Of(doll);
            memory.LastKnown = memory.SampleAt = doll.transform.position;
            memory.SeenAt = memory.SampleTime = Time.time;
            memory.Heading = Vector3.zero;
        }

        /// <summary>Still in sight during a chase: remember where, and which way it is going.</summary>
        public void KeepSeeing(DMDoll doll)
        {
            Memory memory = Of(doll);
            memory.SeenAt = Time.time;
            memory.LastKnown = doll.transform.position;
            if (Time.time - memory.SampleTime > HeadingSampleSeconds)
            {
                Vector3 moved = memory.LastKnown - memory.SampleAt;
                moved.y = 0f;
                memory.Heading = moved / Mathf.Max(0.01f, Time.time - memory.SampleTime);
                memory.SampleAt = memory.LastKnown;
                memory.SampleTime = Time.time;
            }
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
            }
        }

        /// <summary>There is no way to whoever is here: leave this place alone for a while.</summary>
        public void GiveUpOn(Vector3 spot)
        {
            unreachableSpot = spot;
            hasUnreachableSpot = true;
            unreachableSince = Time.time;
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
