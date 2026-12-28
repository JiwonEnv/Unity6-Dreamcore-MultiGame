using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// How sure an ear is that someone is there, place by place: every faint sound adds to the place it came from, the nearer
    /// the more, and it fades by itself. Sounds from two corners of a room never add up to one. Used by
    /// <see cref="DMHearingSense"/>.
    /// </summary>
    public class DMSoundMemory
    {
        struct Place
        {
            public Vector3 At;
            public float Level;
            public float Since;
        }

        readonly List<Place> places = new List<Place>();

        public void Clear() => places.Clear();

        /// <summary>How sure it is by now of someone near at (0..1).</summary>
        public float LevelAt(Vector3 at, float now, DMHearingSettings settings)
        {
            int i = Nearest(at, settings.samePlaceMetres);
            return i < 0 ? 0f : Faded(places[i], now, settings);
        }

        /// <summary>One more faint sound. True: sure enough to go there, and that place starts over.</summary>
        public bool Add(Vector3 at, float strength, float now, DMHearingSettings settings)
        {
            for (int i = places.Count - 1; i >= 0; i--)
            {
                if (Faded(places[i], now, settings) <= 0f)
                {
                    places.RemoveAt(i);
                }
            }
            int near = Nearest(at, settings.samePlaceMetres);
            float level = strength;
            if (near >= 0)
            {
                level += Faded(places[near], now, settings);
                places.RemoveAt(near);
            }
            if (level >= 1f)
            {
                return true;
            }
            // The place moves along with whoever walks there.
            places.Add(new Place { At = at, Level = level, Since = now });
            return false;
        }

        static float Faded(Place place, float now, DMHearingSettings settings) =>
            Mathf.Max(0f, place.Level - (now - place.Since) / settings.forgetSeconds);

        int Nearest(Vector3 at, float within)
        {
            int nearest = -1;
            for (int i = 0; i < places.Count; i++)
            {
                float away = Vector3.Distance(places[i].At, at);
                if (away <= within)
                {
                    within = away;
                    nearest = i;
                }
            }
            return nearest;
        }
    }
}
