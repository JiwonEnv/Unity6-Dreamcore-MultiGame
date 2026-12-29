using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace DreamMovers
{
    /// <summary>
    /// Wandering through the whole house by itself: it spreads places over everything that can be walked to, remembers when it
    /// was last near each, and picks the next one by how long ago that was, how far the walk is and whether it lies ahead.
    /// It is never told where the dolls are. Knows no monster: the brain walks, stops and listens. Server only.
    /// </summary>
    public class DMRoaming
    {
        /// <summary>The floor is looked through in steps of this (m) for places.</summary>
        const float Step = 1f;
        const float NoteSeconds = 0.25f;

        struct Place
        {
            public Vector3 At;
            /// <summary>When it was last near; minus infinity for never.</summary>
            public float Seen;
        }

        struct Wish
        {
            public int Place;
            public float Worth;
        }

        readonly DMRoamSettings settings;
        readonly List<Place> places = new List<Place>();
        readonly List<Wish> wishes = new List<Wish>();
        readonly NavMeshPath path = new NavMeshPath();
        float notedAt;

        public DMRoaming(DMRoamSettings settings) => this.settings = settings;

        public int Count => places.Count;
        public Vector3 PlaceAt(int index) => places[index].At;
        public bool IsReady => places.Count > 0;

        /// <summary>Lays out the places, everywhere one can walk to from here.</summary>
        public void Begin(Vector3 from, int areaMask)
        {
            places.Clear();
            List<Vector3> floor = Floor(areaMask);
            // The most open spots first: the middles of rooms, then what is left between them.
            var room = new Dictionary<Vector3, float>();
            foreach (Vector3 at in floor)
            {
                room[at] = NavMesh.FindClosestEdge(at, out NavMeshHit edge, areaMask) ? edge.distance : 0f;
            }
            floor.Sort((a, b) => room[b].CompareTo(room[a]));
            foreach (Vector3 at in floor)
            {
                bool taken = false;
                foreach (Place other in places)
                {
                    taken |= (other.At - at).sqrMagnitude < settings.spacing * settings.spacing;
                }
                if (!taken && DMSearchPlanner.TryWalkLength(from, at, areaMask, path, out _))
                {
                    places.Add(new Place { At = at, Seen = float.NegativeInfinity });
                }
            }
        }

        /// <summary>A grid of points over the walkable floor.</summary>
        static List<Vector3> Floor(int areaMask)
        {
            var points = new List<Vector3>();
            NavMeshTriangulation mesh = NavMesh.CalculateTriangulation();
            for (int i = 0; i + 2 < mesh.indices.Length; i += 3)
            {
                if ((areaMask & (1 << mesh.areas[i / 3])) == 0)
                {
                    continue;
                }
                Vector3 a = mesh.vertices[mesh.indices[i]], b = mesh.vertices[mesh.indices[i + 1]], c = mesh.vertices[mesh.indices[i + 2]];
                Vector3 low = Vector3.Min(a, Vector3.Min(b, c)), high = Vector3.Max(a, Vector3.Max(b, c));
                float whole = (b.x - a.x) * (c.z - a.z) - (c.x - a.x) * (b.z - a.z);
                if (Mathf.Abs(whole) < 0.0001f)
                {
                    continue;
                }
                for (float x = Mathf.Ceil(low.x / Step) * Step; x <= high.x; x += Step)
                {
                    for (float z = Mathf.Ceil(low.z / Step) * Step; z <= high.z; z += Step)
                    {
                        float v = ((x - a.x) * (c.z - a.z) - (c.x - a.x) * (z - a.z)) / whole;
                        float w = ((b.x - a.x) * (z - a.z) - (x - a.x) * (b.z - a.z)) / whole;
                        if (v >= 0f && w >= 0f && v + w <= 1f)
                        {
                            points.Add(new Vector3(x, a.y + v * (b.y - a.y) + w * (c.y - a.y), z));
                        }
                    }
                }
            }
            return points;
        }

        /// <summary>Every frame while it is anywhere: the places it is near now count as visited.</summary>
        public void Note(Vector3 position, int areaMask, float now)
        {
            if (now - notedAt < NoteSeconds)
            {
                return;
            }
            notedAt = now;
            for (int i = 0; i < places.Count; i++)
            {
                Place place = places[i];
                // Not through a wall.
                if ((place.At - position).sqrMagnitude < settings.passMetres * settings.passMetres
                    && !NavMesh.Raycast(position, place.At, out _, areaMask))
                {
                    place.Seen = now;
                    places[i] = place;
                }
            }
        }

        /// <summary>0..1, how much it wants to be there again: 1 where it never was, or long ago.</summary>
        public float FreshnessOf(int index, float now) => Mathf.Clamp01((now - places[index].Seen) / settings.forgetSeconds);

        /// <summary>Where to walk next from here. False when there is nowhere.</summary>
        public bool TryNext(Vector3 from, Vector3 heading, int areaMask, float now, out Vector3 place)
        {
            place = from;
            heading.y = 0f;
            wishes.Clear();
            for (int i = 0; i < places.Count; i++)
            {
                Vector3 to = places[i].At - from;
                to.y = 0f;
                if (to.magnitude < settings.passMetres || !DMSearchPlanner.TryWalkLength(from, places[i].At, areaMask, path, out float walk))
                {
                    continue;
                }
                // Which way it would set off, not where the place lies: the way out of a room may be behind it.
                Vector3 off = path.corners.Length > 1 ? path.corners[1] - from : to;
                off.y = 0f;
                float turned = heading.sqrMagnitude > 0.01f && off.sqrMagnitude > 0.01f ? Vector3.Angle(heading, off) / 180f : 0f;
                float fresh = FreshnessOf(i, now);
                // Squared: what it saw just now is hardly worth a thought.
                wishes.Add(new Wish { Place = i, Worth = fresh * fresh * Mathf.Lerp(1f, settings.behind, turned) / (settings.nearMetres + walk) });
            }
            if (wishes.Count == 0)
            {
                return false;
            }
            wishes.Sort((a, b) => b.Worth.CompareTo(a.Worth));
            int best = Mathf.Min(settings.choices, wishes.Count);
            float all = 0f;
            for (int i = 0; i < best; i++)
            {
                all += wishes[i].Worth;
            }
            float drawn = Random.value * all;
            int chosen = 0;
            while (chosen < best - 1 && drawn > wishes[chosen].Worth)
            {
                drawn -= wishes[chosen].Worth;
                chosen++;
            }
            place = places[wishes[chosen].Place].At;
            return true;
        }
    }
}
