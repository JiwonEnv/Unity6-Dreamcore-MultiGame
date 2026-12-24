using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace DreamMovers
{
    /// <summary>
    /// Picks the spots to look at after losing someone: where they were last seen, then ahead of it the way they were going
    /// and to the sides (<see cref="DMSearchSettings.nextSpots"/>). Only spots that can be walked to without a long way round, and no repeats. Knows no monster, so any
    /// brain can use it.
    /// </summary>
    public class DMSearchPlanner
    {
        static readonly float[] AroundTurns = { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f };

        readonly List<Vector3> spots = new List<Vector3>();
        NavMeshPath path;

        /// <summary>In the order to look at them; the last known spot first.</summary>
        public IReadOnlyList<Vector3> Spots => spots;

        public void Clear() => spots.Clear();

        /// <summary>start: the last known spot, already on the navmesh. heading: flat, m/s; standing still leaves only the start.</summary>
        public void Plan(DMSearchSettings settings, Vector3 lastKnown, Vector3 start, Vector3 heading, int areaMask)
        {
            spots.Clear();
            spots.Add(start);
            heading.y = 0f;
            if (heading.magnitude < 0.3f)
            {
                return;
            }
            Vector3 ahead = heading.normalized;
            Vector3 aside = Vector3.Cross(Vector3.up, ahead) * (Random.value < 0.5f ? -1f : 1f);
            foreach (Vector2 next in settings.nextSpots)
            {
                Add(settings, lastKnown + aside * next.x + ahead * next.y, areaMask);
            }
            // Walls took some of them: the rest from all around, the way it was heading first.
            foreach (float turn in AroundTurns)
            {
                if (spots.Count >= settings.minSpots)
                {
                    break;
                }
                Add(settings, lastKnown + Quaternion.Euler(0f, turn, 0f) * ahead * settings.aroundRadius, areaMask);
            }
        }

        void Add(DMSearchSettings settings, Vector3 wanted, int areaMask)
        {
            if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, 1.5f, areaMask))
            {
                return;
            }
            Vector3 spot = hit.position;
            path ??= new NavMeshPath();
            // Next door by a long way round is not where the doll went.
            if (!TryWalkLength(spots[0], spot, areaMask, path, out float walk) || walk > Vector3.Distance(spots[0], spot) * settings.maxDetour + 1f)
            {
                return;
            }
            foreach (Vector3 other in spots)
            {
                if ((other - spot).sqrMagnitude < settings.minSpacing * settings.minSpacing)
                {
                    return;
                }
            }
            spots.Add(spot);
        }

        /// <summary>How long the walk is, or false when there is none all the way.</summary>
        public static bool TryWalkLength(Vector3 from, Vector3 to, int areaMask, NavMeshPath path, out float length)
        {
            length = 0f;
            if (!NavMesh.CalculatePath(from, to, areaMask, path) || path.status != NavMeshPathStatus.PathComplete)
            {
                return false;
            }
            Vector3[] corners = path.corners;
            for (int i = 1; i < corners.Length; i++)
            {
                length += Vector3.Distance(corners[i - 1], corners[i]);
            }
            return true;
        }
    }
}
