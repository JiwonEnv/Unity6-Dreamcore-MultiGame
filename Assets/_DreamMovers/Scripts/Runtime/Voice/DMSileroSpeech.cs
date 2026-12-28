using System;
using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>Tells speech with <see cref="DMSileroNet"/>: brings any sample rate to its own and remembers each speaker apart.</summary>
    public sealed class DMSileroSpeech : IDMSpeechDetector
    {
        class Speaker
        {
            public readonly float[] sound = new float[DMSileroNet.Before + DMSileroNet.Step];
            public readonly float[] memory = new float[DMSileroNet.Memory];
            public int filled = DMSileroNet.Before;
            /// <summary>The new sample being put together: what is added up so far, and how much of its time is still to come (in given samples).</summary>
            public float sum;
            public float left;
        }

        readonly DMSileroNet net;
        readonly float sure;
        readonly Dictionary<ulong, Speaker> speakers = new Dictionary<ulong, Speaker>();

        /// <param name="file">The network's file.</param>
        /// <param name="sure">From how likely on it counts as speech (0..1).</param>
        public DMSileroSpeech(byte[] file, float sure)
        {
            net = new DMSileroNet(file);
            this.sure = sure;
        }

        public float SpeechIn(ulong speaker, float[] samples, int count, int sampleRate)
        {
            float step = (float)sampleRate / DMSileroNet.SampleRate;
            if (!speakers.TryGetValue(speaker, out Speaker one))
            {
                speakers.Add(speaker, one = new Speaker { left = step });
            }
            float speech = 0f;
            for (int i = 0; i < count; i++)
            {
                // Each new sample is the average over its own time: that also takes away pitches too high for the new rate.
                float unused = 1f;
                while (unused >= one.left)
                {
                    unused -= one.left;
                    one.sound[one.filled++] = (one.sum + samples[i] * one.left) / step;
                    one.sum = 0f;
                    one.left = step;
                    if (one.filled == one.sound.Length)
                    {
                        if (net.Hear(one.sound, one.memory) >= sure)
                        {
                            speech += (float)DMSileroNet.Step / DMSileroNet.SampleRate;
                        }
                        Array.Copy(one.sound, DMSileroNet.Step, one.sound, 0, DMSileroNet.Before);
                        one.filled = DMSileroNet.Before;
                    }
                }
                one.sum += samples[i] * unused;
                one.left -= unused;
            }
            return speech;
        }

        public void Forget(ulong speaker) => speakers.Remove(speaker);

        public void Dispose()
        {
            speakers.Clear();
            net.Dispose();
        }
    }
}
