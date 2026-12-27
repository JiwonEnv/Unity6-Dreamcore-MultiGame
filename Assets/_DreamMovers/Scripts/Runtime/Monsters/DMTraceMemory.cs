using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Where a monster remembers every thing to be. Seeing one lie somewhere else tells it that someone was here; it never
    /// knows who. Things in a hand or still rolling do not count, nor what lies where it cannot go. Knows no monster, so any
    /// brain can use it. Server only.
    /// </summary>
    public class DMTraceMemory
    {
        const float Still = 0.2f;

        readonly DMTraceSettings settings;
        readonly Dictionary<DMValuable, Vector3> places = new Dictionary<DMValuable, Vector3>();
        bool knowsTheHouse;
        float nextLook;

        public DMTraceMemory(DMTraceSettings settings) => this.settings = settings;

        /// <summary>True when it sees something out of its place: place is where that lies, way how it got there from where it was.</summary>
        public bool Look(DMSightSense eyes, Vector3 look, float now, out Vector3 place, out Vector3 way)
        {
            place = way = Vector3.zero;
            if (!knowsTheHouse)
            {
                // The house as it was before anyone came.
                knowsTheHouse = true;
                foreach (DMValuable thing in DMValuable.All)
                {
                    places[thing] = thing.Body.worldCenterOfMass;
                }
            }
            if (now < nextLook)
            {
                return false;
            }
            nextLook = now + settings.lookInterval;
            foreach (DMValuable thing in DMValuable.All)
            {
                Vector3 at = thing.Body.worldCenterOfMass;
                bool known = places.TryGetValue(thing, out Vector3 before);
                if (known && (at - before).sqrMagnitude < settings.movedDistance * settings.movedDistance)
                {
                    continue;
                }
                if (!Lies(thing) || DMSafeZone.Contains(at) || !eyes.SeesThing(at, thing.transform, settings.range, look))
                {
                    continue;
                }
                if (!known)
                {
                    // Came out of a pocket or a wardrobe: nothing to compare it with.
                    places[thing] = at;
                    continue;
                }
                place = at;
                way = at - before;
                way.y = 0f;
                nextLook = now + settings.restSeconds;
                Learn(at);
                return true;
            }
            return false;
        }

        /// <summary>From now on this is how it looks around here.</summary>
        void Learn(Vector3 around)
        {
            foreach (DMValuable thing in DMValuable.All)
            {
                Vector3 at = thing.Body.worldCenterOfMass;
                if (Lies(thing) && (at - around).sqrMagnitude <= settings.learnRadius * settings.learnRadius)
                {
                    places[thing] = at;
                }
            }
        }

        static bool Lies(DMValuable thing) => thing.NumHolders == 0 && !thing.IsPocketed && !thing.IsExtracted
            && (thing.Body.isKinematic || thing.Body.linearVelocity.sqrMagnitude < Still * Still);
    }
}
