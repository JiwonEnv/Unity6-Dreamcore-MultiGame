namespace DreamMovers.Sandbox
{
    /// <summary>What a walker does for a tenth of a second: one of a few speeds and one of a few turns, so a net can weigh them against each other.</summary>
    public readonly struct MimicStep
    {
        /// <summary>Seconds one step lasts.</summary>
        public const float Seconds = 0.1f;
        /// <summary>Meters per second: standing, walking, running.</summary>
        public static readonly float[] Speeds = { 0f, 2.6f, 4.4f };
        /// <summary>Degrees per second, right is positive.</summary>
        public static readonly float[] Turns = { -240f, -100f, -35f, 0f, 35f, 100f, 240f };

        public readonly int Speed;
        public readonly int Turn;

        public MimicStep(int speed, int turn)
        {
            Speed = speed;
            Turn = turn;
        }

        /// <summary>The step closest to how somebody really moved.</summary>
        public static MimicStep Closest(float speed, float turn) => new MimicStep(Nearest(Speeds, speed), Nearest(Turns, turn));

        static int Nearest(float[] values, float value)
        {
            int best = 0;
            for (int i = 1; i < values.Length; i++)
            {
                if (System.Math.Abs(values[i] - value) < System.Math.Abs(values[best] - value))
                {
                    best = i;
                }
            }
            return best;
        }
    }
}
