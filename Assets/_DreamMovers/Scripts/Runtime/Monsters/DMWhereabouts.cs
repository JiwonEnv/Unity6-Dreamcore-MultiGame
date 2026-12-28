using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace DreamMovers
{
    /// <summary>
    /// A monster's guess where the doll it lost may be by now: a map of the floor around where it was last seen, each cell
    /// with a chance. The chance starts where the doll could have run to meanwhile, more of it the way it was heading, and
    /// spreads on as time goes by. What the monster looks at loses chance as fast as it would have noticed someone keeping low
    /// there: a glance from afar rules out little, a good look from near by nearly all. It then goes where most of it is
    /// left nearby (the occupancy map of D. Isla, the search map of The Last of Us). It is never told where the doll really
    /// is. Walls count by themselves: chance only moves where one can walk. Knows no monster, so any one with eyes can use it.
    /// </summary>
    public class DMWhereabouts
    {
        const int Sides = 8;
        /// <summary>A crouched doll's middle (m above the floor).</summary>
        const float LowBody = 0.45f;
        /// <summary>Looking and spreading happen this often (s), a part of the cells at a time.</summary>
        const float StepSeconds = 0.1f;
        const int Parts = 3;
        /// <summary>Less than this much of the whole is as good as nothing.</summary>
        const float Nothing = 0.0005f;

        static readonly Vector2Int[] Ways =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(-1, -1), new Vector2Int(1, -1), new Vector2Int(-1, 1)
        };

        readonly List<Vector3> cells = new List<Vector3>();
        readonly List<Vector2Int> keys = new List<Vector2Int>();
        /// <summary>Along the floor from where it was last seen (m).</summary>
        readonly List<float> walks = new List<float>();
        /// <summary>The cells next to each one, <see cref="Sides"/> at a time; -1 for a wall.</summary>
        readonly List<int> next = new List<int>();
        readonly Dictionary<Vector2Int, int> byKey = new Dictionary<Vector2Int, int>();
        readonly Queue<int> open = new Queue<int>();
        float[] chance = new float[0];
        float[] moved = new float[0];
        float[] way = new float[0];

        DMSearchSettings settings;
        float untilStep;
        int part;
        int goal = -1;
        float goalHad;

        public int Count => cells.Count;
        public Vector3 CellAt(int index) => cells[index];
        /// <summary>0..1; all cells together make 1, until it has looked everywhere.</summary>
        public float ChanceAt(int index) => chance[index];

        public void Clear()
        {
            cells.Clear();
            keys.Clear();
            walks.Clear();
            next.Clear();
            byKey.Clear();
            open.Clear();
            goal = -1;
        }

        /// <param name="start">Where it was last seen, on the navmesh.</param>
        /// <param name="heading">Flat, which way it was going then; zero when that is not known.</param>
        /// <param name="unseenFor">How long ago that is (s).</param>
        public void Begin(DMSearchSettings search, Vector3 start, Vector3 heading, float unseenFor, int areaMask)
        {
            Clear();
            settings = search;
            untilStep = 0f;
            Flood(start, areaMask);
            if (chance.Length < cells.Count)
            {
                chance = new float[cells.Count];
                moved = new float[cells.Count];
                way = new float[cells.Count];
            }
            heading.y = 0f;
            float reach = Mathf.Clamp(settings.guessSpeed * unseenFor, settings.guessCell * 1.5f, settings.guessRadius);
            for (int i = 0; i < cells.Count; i++)
            {
                Vector3 off = cells[i] - start;
                off.y = 0f;
                float turned = heading.sqrMagnitude > 0.01f && off.sqrMagnitude > 0.01f ? Vector3.Angle(heading, off) / 180f : 0f;
                chance[i] = walks[i] <= reach ? Mathf.Lerp(1f, settings.guessBehind, turned) : 0f;
            }
            Even();
        }

        /// <summary>Every cell that can be walked to from start, and which ones are next to each other.</summary>
        void Flood(Vector3 start, int areaMask)
        {
            Add(start, Vector2Int.zero, 0f);
            while (open.Count > 0)
            {
                int at = open.Dequeue();
                for (int side = 0; side < Sides; side++)
                {
                    Vector2Int key = keys[at] + Ways[side];
                    if (!byKey.TryGetValue(key, out int other))
                    {
                        Vector3 wanted = start + new Vector3(key.x, 0f, key.y) * settings.guessCell;
                        wanted.y = cells[at].y;
                        float walk = walks[at] + settings.guessCell * (side < 4 ? 1f : 1.414f);
                        if (walk > settings.guessRadius || !NavMesh.SamplePosition(wanted, out NavMeshHit hit, settings.guessCell * 0.7f, areaMask)
                            || NavMesh.Raycast(cells[at], hit.position, out _, areaMask))
                        {
                            continue;
                        }
                        other = Add(hit.position, key, walk);
                    }
                    else if (NavMesh.Raycast(cells[at], cells[other], out _, areaMask))
                    {
                        continue;
                    }
                    next[at * Sides + side] = other;
                }
            }
        }

        int Add(Vector3 position, Vector2Int key, float walk)
        {
            int index = cells.Count;
            cells.Add(position);
            keys.Add(key);
            walks.Add(walk);
            for (int i = 0; i < Sides; i++)
            {
                next.Add(-1);
            }
            byKey[key] = index;
            open.Enqueue(index);
            return index;
        }

        /// <summary>Every frame while searching: what is in view and empty is ruled out, the rest spreads on.</summary>
        public void Look(DMSightSense eyes, Vector3 look, float deltaTime)
        {
            untilStep -= deltaTime;
            if (cells.Count == 0 || untilStep > 0f)
            {
                return;
            }
            untilStep = StepSeconds;
            part = (part + 1) % Parts;
            for (int i = part; i < cells.Count; i += Parts)
            {
                if (chance[i] > 0f)
                {
                    chance[i] *= Mathf.Exp(-eyes.RateAt(cells[i] + Vector3.up * LowBody, look) * settings.guessSure * StepSeconds * Parts);
                }
            }
            Spread(Mathf.Clamp01(settings.guessSpread * StepSeconds));
            Even();
        }

        /// <summary>This share of every cell moves on to the ones next to it.</summary>
        void Spread(float share)
        {
            for (int i = 0; i < cells.Count; i++)
            {
                moved[i] = chance[i];
            }
            for (int i = 0; i < cells.Count; i++)
            {
                if (chance[i] <= 0f)
                {
                    continue;
                }
                float each = chance[i] * share / Sides;
                for (int side = 0; side < Sides; side++)
                {
                    int other = next[i * Sides + side];
                    if (other >= 0)
                    {
                        moved[other] += each;
                        moved[i] -= each;
                    }
                }
            }
            (chance, moved) = (moved, chance);
        }

        /// <summary>All together 1 again.</summary>
        void Even()
        {
            float all = 0f;
            for (int i = 0; i < cells.Count; i++)
            {
                all += chance[i];
            }
            for (int i = 0; i < cells.Count && all > 0f; i++)
            {
                chance[i] /= all;
            }
        }

        /// <summary>It has seen for itself that the doll is not where it was going to look.</summary>
        public bool IsGoalRuledOut => goal >= 0 && Around(goal) < goalHad * 0.25f;

        /// <summary>Where to look next from here: much of the chance, not far to walk. False when there is nowhere left.</summary>
        public bool TryNext(Vector3 from, out Vector3 spot)
        {
            spot = from;
            goal = -1;
            MeasureWays(from);
            float best = 0f;
            for (int i = 0; i < cells.Count; i++)
            {
                if (chance[i] < Nothing || float.IsInfinity(way[i]))
                {
                    continue;
                }
                float had = Around(i);
                float worth = had / (settings.guessNear + way[i]);
                if (worth > best)
                {
                    best = worth;
                    goal = i;
                    goalHad = had;
                }
            }
            if (goal < 0)
            {
                return false;
            }
            spot = cells[goal];
            return true;
        }

        /// <summary>The chance on this cell and the ones next to it.</summary>
        float Around(int index)
        {
            float all = chance[index];
            for (int side = 0; side < Sides; side++)
            {
                int other = next[index * Sides + side];
                all += other >= 0 ? chance[other] : 0f;
            }
            return all;
        }

        /// <summary>How far it is to walk from here to every cell, around the walls.</summary>
        void MeasureWays(Vector3 from)
        {
            int start = -1;
            float nearest = float.MaxValue;
            for (int i = 0; i < cells.Count; i++)
            {
                way[i] = float.PositiveInfinity;
                float off = (cells[i] - from).sqrMagnitude;
                if (off < nearest)
                {
                    nearest = off;
                    start = i;
                }
            }
            if (start < 0)
            {
                return;
            }
            way[start] = Mathf.Sqrt(nearest);
            open.Clear();
            open.Enqueue(start);
            while (open.Count > 0)
            {
                int at = open.Dequeue();
                for (int side = 0; side < Sides; side++)
                {
                    int other = next[at * Sides + side];
                    float walk = way[at] + settings.guessCell * (side < 4 ? 1f : 1.414f);
                    if (other >= 0 && walk < way[other] - 0.01f)
                    {
                        way[other] = walk;
                        open.Enqueue(other);
                    }
                }
            }
        }

        /// <summary>-dmshowsenses: a pole on every cell, as high as its chance.</summary>
        public void Draw(float seconds)
        {
            for (int i = 0; i < cells.Count; i++)
            {
                Debug.DrawLine(cells[i], cells[i] + Vector3.up * (0.05f + chance[i] * 20f), i == goal ? Color.red : Color.cyan, seconds);
            }
        }
    }
}
