using System;

namespace DreamMovers.Sandbox
{
    /// <summary>What a walker knows when it decides: how far the walls are around it, and what it did in the last second.</summary>
    public class MimicSenses
    {
        public const int Rays = 9;
        public const int Remembered = 10;
        const float Farthest = 8f;
        /// <summary>From the far left to the far right of where it faces, degrees.</summary>
        const float Spread = 240f;

        /// <summary>How many numbers it is.</summary>
        public static int Size => Rays + Remembered * 2 + 2;

        readonly MimicStep[] past = new MimicStep[Remembered];
        float standing;
        float walking;

        public void Did(MimicStep step)
        {
            Array.Copy(past, 0, past, 1, Remembered - 1);
            past[0] = step;
            standing = step.Speed == 0 ? standing + MimicStep.Seconds : 0f;
            walking = step.Speed == 0 ? 0f : walking + MimicStep.Seconds;
        }

        /// <param name="distance">How far it is to a wall, for an angle against where it faces (degrees).</param>
        public void Write(float[] into, Func<float, float> distance)
        {
            int at = 0;
            for (int i = 0; i < Rays; i++)
            {
                float angle = -Spread * 0.5f + Spread * i / (Rays - 1);
                into[at++] = 1f - Math.Min(distance(angle), Farthest) / Farthest;
            }
            foreach (MimicStep step in past)
            {
                into[at++] = step.Speed * 0.5f;
                into[at++] = MimicStep.Turns[step.Turn] / 240f;
            }
            into[at++] = Math.Min(standing, 5f) / 5f;
            into[at] = Math.Min(walking, 10f) / 10f;
        }
    }
}
