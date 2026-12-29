using System;

namespace DreamMovers
{
    /// <summary>
    /// Makes even pieces of what a microphone gives: at the rate that is sent, without the rumble below voices, and without
    /// the pieces in which nobody speaks. All numbers: <see cref="DMMicSettings"/>.
    /// </summary>
    public class DMMicCutter
    {
        readonly DMMicSettings settings;
        readonly float[] turned;
        readonly float[] waiting;
        readonly float lowPull;
        DMResampler resampler;
        int stored;
        float lastIn;
        float lastOut;
        float openFor;

        public DMMicCutter(DMMicSettings settings)
        {
            this.settings = settings;
            PieceSamples = settings.PieceSamples;
            turned = new float[settings.rate];
            waiting = new float[settings.rate * 2];
            float slow = 1f / (2f * MathF.PI * settings.lowCut);
            lowPull = slow / (slow + 1f / settings.rate);
        }

        public int PieceSamples { get; }

        /// <summary>Forget what was said before.</summary>
        public void Clear()
        {
            stored = 0;
            openFor = 0f;
            resampler = null;
        }

        public void Push(float[] samples, int count, int rate)
        {
            if (resampler == null || resampler.From != rate)
            {
                resampler = new DMResampler(rate, settings.rate);
            }
            int made = Math.Min(resampler.Run(samples, count, turned), waiting.Length - stored);
            for (int i = 0; i < made; i++)
            {
                lastOut = lowPull * (lastOut + turned[i] - lastIn);
                lastIn = turned[i];
                waiting[stored++] = lastOut;
            }
        }

        /// <summary>The next piece with a voice in it. False when there is none yet.</summary>
        public bool Take(float[] piece)
        {
            while (stored >= PieceSamples)
            {
                Array.Copy(waiting, piece, PieceSamples);
                stored -= PieceSamples;
                Array.Copy(waiting, PieceSamples, waiting, 0, stored);
                float sum = 0f;
                for (int i = 0; i < PieceSamples; i++)
                {
                    sum += piece[i] * piece[i];
                }
                openFor = MathF.Sqrt(sum / PieceSamples) >= settings.quietBelow ? settings.quietAfter : openFor - settings.pieceSeconds;
                if (openFor > 0f)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
