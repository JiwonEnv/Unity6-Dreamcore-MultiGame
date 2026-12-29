using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A cloth that hangs from its upper edge and falls out of a roll: a net of points with weight, held together by threads
    /// that do not stretch, in still air. x to the right, y down, z to the viewer, all from the upper left corner, in pixels.
    /// It always moves in steps of the same length, so it falls the same at every frame rate. Knows nothing about the UI.
    /// </summary>
    public class DMClothSheet
    {
        /// <summary>How it falls. Lengths are in heights of the cloth, so that it looks the same at every size.</summary>
        public struct Feel
        {
            /// <summary>Heights per second, per second: the pull of the ground. More falls faster.</summary>
            public float Gravity;
            /// <summary>How soon the air stops its swinging.</summary>
            public float Air;
            /// <summary>How hard the turning roll throws the last of the cloth towards the viewer.</summary>
            public float Flick;
            /// <summary>How far the rod gives when the whole weight falls into it.</summary>
            public float Dip;
        }

        const int Columns = 9;
        const int Rows = 30;
        const int Rounds = 4;
        /// <summary>Thick linen does not fold sharply: over this many rows it pushes back when it is bent, this hard.</summary>
        const int StiffOver = 6;
        const float Stiff = 0.07f;
        const float Step = 1f / 240f;
        const float LongestFrame = 0.05f;
        /// <summary>The roll is never lighter than this part of the cloth; else it would fall endlessly fast at the end.</summary>
        const float LightestRoll = 0.12f;
        /// <summary>Of the energy of the cloth that comes to rest, what drives on the rest of the roll. The threads take the other.</summary>
        const float HandedOn = 0.35f;
        /// <summary>Of the cords that hold the rod: how fast it comes back up, and how soon it is still.</summary>
        const float CordPull = 420f;
        const float CordCalm = 17f;

        readonly Vector3[] points = new Vector3[Columns * Rows];
        readonly Vector3[] before = new Vector3[Columns * Rows];
        readonly float width;
        readonly float height;
        readonly Feel feel;
        int freeRows = 1;
        float speed;
        float left;
        float dipSpeed;

        /// <summary>How much of it is out of the roll, 0..1.</summary>
        public float Out { get; private set; }
        /// <summary>How far down the rod is pulled now.</summary>
        public float RodDown { get; private set; }

        public DMClothSheet(float width, float height, Feel feel)
        {
            this.width = width;
            this.height = height;
            this.feel = feel;
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = before[i] = new Vector3(RestX(i % Columns), 0f, 0f);
            }
        }

        float RestX(int column) => width * column / (Columns - 1);
        float RestY(int row) => height * row / (Rows - 1);

        public void Move(float seconds)
        {
            for (left += Mathf.Min(seconds, LongestFrame); left >= Step; left -= Step)
            {
                Unwind();
                Fall();
                dipSpeed -= (CordPull * RodDown + CordCalm * dipSpeed) * Step;
                RodDown += dipSpeed * Step;
                for (int round = 0; round < Rounds; round++)
                {
                    HoldTogether();
                }
            }
        }

        /// <summary>A roll that unwinds as it falls: a third of the pull goes into its turning, and it gets faster as it gets lighter.</summary>
        void Unwind()
        {
            if (Out >= 1f)
            {
                return;
            }
            speed += (feel.Gravity * 2f / 3f + HandedOn * 0.5f * speed * speed / Mathf.Max(1f - Out, LightestRoll)) * Step;
            Out = Mathf.Min(1f, Out + speed * Step);
            if (Out >= 1f)
            {
                // Pushed so that it goes down about that far before the cords bring it back.
                dipSpeed = feel.Dip * height * Mathf.Sqrt(CordPull) * 1.8f;
            }
            float edge = Out * height;
            while (freeRows < Rows && (RestY(freeRows) <= edge || Out >= 1f))
            {
                // It leaves the roll with the roll's fall, and thrown forward by its turning, the more the smaller the roll is.
                float thrown = feel.Flick * speed * height * Out;
                for (int column = 0; column < Columns; column++)
                {
                    // One hand never lets go quite as fast as the other.
                    float uneven = Mathf.Lerp(0.88f, 1.12f, column / (Columns - 1f));
                    int i = freeRows * Columns + column;
                    before[i] = points[i] - new Vector3(0f, speed * height, thrown * uneven) * Step;
                }
                freeRows++;
            }
            for (int i = freeRows * Columns; i < points.Length; i++)
            {
                points[i] = new Vector3(RestX(i % Columns), edge, 0f);
            }
        }

        void Fall()
        {
            float kept = Mathf.Exp(-feel.Air * Step);
            float pull = feel.Gravity * height * Step * Step;
            for (int i = Columns; i < freeRows * Columns; i++)
            {
                Vector3 moved = (points[i] - before[i]) * kept;
                before[i] = points[i];
                points[i] += moved + new Vector3(0f, pull, 0f);
            }
        }

        void HoldTogether()
        {
            float across = width / (Columns - 1);
            float down = height / (Rows - 1);
            float slanted = Mathf.Sqrt(across * across + down * down);
            for (int row = 1; row < freeRows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    int i = row * Columns + column;
                    Thread(i - Columns, i, down);
                    if (column > 0)
                    {
                        Thread(i - 1, i, across);
                        Thread(i - Columns - 1, i, slanted);
                        Thread(i - Columns, i - 1, slanted);
                    }
                    if (row >= StiffOver)
                    {
                        KeepStraight(i - StiffOver * Columns, i, down * StiffOver);
                    }
                    if (row == freeRows - 1 && row < Rows - 1)
                    {
                        // The roll below pulls it taut.
                        int held = i + Columns;
                        float between = Mathf.Max(0f, Out * height - RestY(row));
                        points[i] = points[held] + Vector3.ClampMagnitude(points[i] - points[held], between);
                    }
                    // No point can be further from the rod than the cloth between them is long.
                    var top = new Vector3(RestX(column), 0f, 0f);
                    points[i] = top + Vector3.ClampMagnitude(points[i] - top, RestY(row));
                }
            }
        }

        void KeepStraight(int a, int b, float length)
        {
            Vector3 apart = points[b] - points[a];
            float now = apart.magnitude;
            if (now < 0.0001f || now >= length)
            {
                return;
            }
            Vector3 push = apart * ((length - now) / now * Stiff * 0.5f);
            points[b] += push;
            if (a >= Columns)
            {
                points[a] -= push;
            }
        }

        void Thread(int a, int b, float length)
        {
            Vector3 apart = points[b] - points[a];
            float now = apart.magnitude;
            if (now < 0.0001f)
            {
                return;
            }
            Vector3 fix = apart * ((now - length) / now);
            if (a < Columns)
            {
                // Sewn to the rod.
                points[b] -= fix;
                return;
            }
            points[a] += fix * 0.5f;
            points[b] -= fix * 0.5f;
        }

        /// <summary>Where a spot of the cloth is now.</summary>
        /// <param name="across">0 is its left edge, 1 its right one.</param>
        /// <param name="down">0 is its upper edge, 1 its lower one.</param>
        public Vector3 At(float across, float down)
        {
            float x = Mathf.Clamp01(across) * (Columns - 1), y = Mathf.Clamp01(down) * (Rows - 1);
            int column = Mathf.Min((int)x, Columns - 2), row = Mathf.Min((int)y, Rows - 2);
            int i = row * Columns + column;
            return Vector3.Lerp(Vector3.Lerp(points[i], points[i + 1], x - column),
                Vector3.Lerp(points[i + Columns], points[i + Columns + 1], x - column), y - row);
        }

        /// <summary>How far it leans there: above 0 its lower part comes to the viewer, so it faces the light above.</summary>
        public float Lean(float across, float down)
        {
            const float Near = 1f / (Rows - 1);
            Vector3 along = At(across, down + Near) - At(across, down - Near);
            return along.z / Mathf.Max(along.magnitude, 0.001f);
        }
    }
}
