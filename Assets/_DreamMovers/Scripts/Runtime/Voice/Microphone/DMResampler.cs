using System;

namespace DreamMovers
{
    /// <summary>
    /// Changes how many samples a second a running sound has. What the lower rate cannot carry is taken out first, or an "s"
    /// would come back as a whistle.
    /// </summary>
    public class DMResampler
    {
        /// <summary>Waves of the filter on each side: more is cleaner and slower.</summary>
        const int Waves = 8;
        const int PerWave = 256;
        /// <summary>A little under what the rate can carry, for the slope of the filter.</summary>
        const double Under = 0.92d;
        static readonly float[] Filter = MakeFilter();

        readonly double step;
        readonly double narrow;
        readonly int reach;
        float[] kept = new float[4096];
        int stored;
        double at;

        public DMResampler(int from, int to)
        {
            From = from;
            step = (double)from / to;
            narrow = Math.Min(1d, 1d / step) * Under;
            reach = (int)Math.Ceiling(Waves / narrow);
            // Silence before the first sample.
            stored = reach;
            at = reach;
        }

        public int From { get; }

        static float[] MakeFilter()
        {
            var filter = new float[Waves * PerWave + 1];
            for (int i = 0; i < filter.Length; i++)
            {
                double x = Math.PI * i / PerWave;
                double window = 0.5d + 0.5d * Math.Cos(x / Waves);
                filter[i] = (float)((i == 0 ? 1d : Math.Sin(x) / x) * window);
            }
            return filter;
        }

        /// <returns>How many samples were written; the rest of the output's room should be ample.</returns>
        public int Run(float[] input, int count, float[] output)
        {
            if (stored + count > kept.Length)
            {
                Array.Resize(ref kept, (stored + count) * 2);
            }
            Array.Copy(input, 0, kept, stored, count);
            stored += count;
            int made = 0;
            for (; at + reach < stored && made < output.Length; at += step)
            {
                int middle = (int)at;
                double sum = 0d;
                for (int i = middle - reach + 1; i <= middle + reach; i++)
                {
                    int place = (int)(Math.Abs(i - at) * narrow * PerWave + 0.5d);
                    if (place < Filter.Length)
                    {
                        sum += kept[i] * Filter[place];
                    }
                }
                output[made++] = (float)(sum * narrow);
            }
            int done = Math.Min((int)at - reach, stored);
            if (done > 0)
            {
                Array.Copy(kept, done, kept, 0, stored - done);
                stored -= done;
                at -= done;
            }
            return made;
        }
    }
}
