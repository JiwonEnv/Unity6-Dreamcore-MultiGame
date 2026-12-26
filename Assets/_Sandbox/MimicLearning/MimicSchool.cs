using System;
using System.Linq;

namespace DreamMovers.Sandbox
{
    /// <summary>Teaches a net to do as recorded, keeping a part aside to see whether it learned or only memorized.</summary>
    public static class MimicSchool
    {
        public readonly struct Report
        {
            public readonly float Before;
            public readonly float After;
            public readonly float Seconds;

            public Report(float before, float after, float seconds)
            {
                Before = before;
                After = after;
                Seconds = seconds;
            }
        }

        const int Handful = 64;

        public static Report Teach(MimicNet net, float[][] inputs, MimicStep[] steps, int passes, float rate, int seed)
        {
            var random = new Random(seed);
            // The last tenth is never trained on.
            int kept = inputs.Length / 10;
            int[] order = Enumerable.Range(0, inputs.Length - kept).ToArray();
            float before = Test(net, inputs, steps, kept);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int pass = 0; pass < passes; pass++)
            {
                for (int i = order.Length - 1; i > 0; i--)
                {
                    int other = random.Next(i + 1);
                    (order[i], order[other]) = (order[other], order[i]);
                }
                // Smaller steps toward the end.
                float now = rate * (1f - 0.9f * pass / passes);
                for (int from = 0; from + Handful <= order.Length; from += Handful)
                {
                    net.Train(inputs, steps, order, from, Handful, now);
                }
            }
            return new Report(before, Test(net, inputs, steps, kept), (float)watch.Elapsed.TotalSeconds);
        }

        static float Test(MimicNet net, float[][] inputs, MimicStep[] steps, int kept)
        {
            float sum = 0f;
            for (int i = inputs.Length - kept; i < inputs.Length; i++)
            {
                sum += net.Surprise(inputs[i], steps[i]);
            }
            return sum / kept;
        }
    }
}
