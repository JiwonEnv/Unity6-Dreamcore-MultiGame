using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Keeps the butler's pressure on the players even (as the director in Alien: Isolation does): after a long chase it
    /// patrols away from them for a while, after a long quiet spell it heads their way once. Server only; the numbers are
    /// in <see cref="DMButlerProfile"/>.
    /// </summary>
    public class DMButlerDirector
    {
        readonly DMButlerProfile profile;
        float quietSince;
        float breatherUntil;

        public DMButlerDirector(DMButlerProfile profile) => this.profile = profile;

        /// <summary>0..1, how hard the players have been pressed lately.</summary>
        public float Menace { get; private set; }

        /// <summary>On a breather after a hard chase.</summary>
        public bool OnBreather => Time.time < breatherUntil;

        /// <summary>Every frame: pressure rises while chasing or close to a doll, and fades slowly otherwise.</summary>
        public void Watch(Vector3 position, bool chasing, float deltaTime)
        {
            float nearest = float.MaxValue;
            foreach (DMDoll doll in DMDoll.All)
            {
                if (!doll.IsHiding && !doll.IsDowned)
                {
                    nearest = Mathf.Min(nearest, Vector3.Distance(doll.transform.position, position));
                }
            }
            float change = chasing ? 1f / 20f : nearest < 6f ? 1f / 40f : -1f / 60f;
            Menace = Mathf.Clamp01(Menace + deltaTime * change);
            if (Menace >= 0.1f)
            {
                quietSince = 0f;
            }
            else if (quietSince == 0f)
            {
                quietSince = Time.time;
            }
        }

        /// <summary>A chase or a search is over: if it was a lot, back off for a while.</summary>
        public void HuntEnded(string who)
        {
            if (Menace > profile.breatherAbove)
            {
                breatherUntil = Time.time + profile.breatherSeconds;
                Debug.Log($"[DreamMovers] {who}: pressure {Menace:0.00} after the hunt, taking a {profile.breatherSeconds:0} s breather away from the players");
            }
        }

        /// <summary>
        /// The patrol point to head for next. On a breather, the one farthest from every doll; after a long quiet spell,
        /// once, the one nearest a doll; otherwise the planned one (the loop goes on).
        /// </summary>
        public int NextPoint(IReadOnlyList<Vector3> points, int planned, string who)
        {
            if (points.Count < 2 || DMDoll.All.Count == 0)
            {
                return planned;
            }
            bool breather = OnBreather;
            bool seek = !breather && quietSince > 0f && Time.time - quietSince > profile.quietSeconds;
            if (!breather && !seek)
            {
                return planned;
            }
            int chosen = planned;
            float bestScore = breather ? float.MinValue : float.MaxValue;
            for (int i = 0; i < points.Count; ++i)
            {
                float nearest = float.MaxValue;
                foreach (DMDoll doll in DMDoll.All)
                {
                    // Hidden dolls do not count: it has no way of knowing where they are.
                    if (!doll.IsHiding && !doll.IsDowned)
                    {
                        nearest = Mathf.Min(nearest, (doll.transform.position - points[i]).sqrMagnitude);
                    }
                }
                if (nearest == float.MaxValue)
                {
                    return planned;
                }
                if (breather ? nearest > bestScore : nearest < bestScore)
                {
                    bestScore = nearest;
                    chosen = i;
                }
            }
            if (seek)
            {
                // Once per quiet spell.
                quietSince = Time.time;
                Debug.Log($"[DreamMovers] {who}: quiet for {profile.quietSeconds:0} s, heading toward the players");
            }
            return chosen;
        }
    }
}
