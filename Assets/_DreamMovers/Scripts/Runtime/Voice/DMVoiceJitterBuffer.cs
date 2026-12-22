using System;

namespace DreamMovers
{
    /// <summary>
    /// Evens out voice pieces that arrive at uneven times: waits until a little is stored, then plays steadily. Late and
    /// repeated pieces are dropped, lost ones become silence of the same length, and a backlog is skipped so voices never
    /// fall further and further behind. Written by the main thread and read by the audio thread.
    /// </summary>
    public class DMVoiceJitterBuffer
    {
        /// <summary>More lost pieces than this in a row are a new start, not a gap to fill.</summary>
        const int LongestGap = 5;

        readonly object gate = new object();
        readonly float[] ring;
        readonly int target;
        readonly int most;
        int readAt;
        int stored;
        bool playing;
        bool any;
        ushort lastSequence;
        float level;

        /// <param name="targetSamples">Stored before playing starts.</param>
        /// <param name="mostSamples">A backlog longer than this is cut back to the target.</param>
        public DMVoiceJitterBuffer(int targetSamples, int mostSamples)
        {
            target = Math.Max(1, targetSamples);
            most = Math.Max(target + 1, mostSamples);
            // Room for a whole backlog and one more piece of up to a second or so.
            ring = new float[most * 2 + 48000];
        }

        public int Stored { get { lock (gate) { return stored; } } }

        /// <summary>Loudness (RMS) of what was played last, 0 when silent.</summary>
        public float Level { get { lock (gate) { return level; } } }

        /// <summary>Main thread. False: dropped (late or repeated).</summary>
        public bool Push(ushort sequence, float[] samples, int count)
        {
            lock (gate)
            {
                count = Math.Min(count, Math.Min(samples.Length, 48000));
                if (any)
                {
                    // Wraps around at 65535.
                    int ahead = (short)(ushort)(sequence - lastSequence);
                    if (ahead <= 0 && ahead > -1000)
                    {
                        return false;
                    }
                    int lost = ahead - 1;
                    if (lost > 0 && lost <= LongestGap && playing)
                    {
                        Write(null, Math.Min(lost * count, most));
                    }
                }
                any = true;
                lastSequence = sequence;
                Write(samples, count);
                if (stored > most)
                {
                    Skip(stored - target);
                }
                return true;
            }
        }

        /// <summary>Audio thread: fills count samples from offset, with silence where there is nothing to play.</summary>
        public void Read(float[] output, int offset, int count)
        {
            lock (gate)
            {
                if (!playing && stored >= target)
                {
                    playing = true;
                }
                int take = playing ? Math.Min(count, stored) : 0;
                double sum = 0d;
                for (int i = 0; i < take; i++)
                {
                    float sample = ring[readAt];
                    readAt = readAt + 1 == ring.Length ? 0 : readAt + 1;
                    output[offset + i] = sample;
                    sum += sample * sample;
                }
                stored -= take;
                Array.Clear(output, offset + take, count - take);
                if (take < count)
                {
                    // Ran dry (a pause in the talking, or the network): collect again before going on.
                    playing = false;
                }
                level = take > 0 ? (float)Math.Sqrt(sum / count) : 0f;
            }
        }

        public void Clear()
        {
            lock (gate)
            {
                readAt = 0;
                stored = 0;
                playing = false;
                any = false;
                level = 0f;
            }
        }

        void Write(float[] samples, int count)
        {
            if (stored + count > ring.Length)
            {
                Skip(stored + count - ring.Length);
            }
            int at = (readAt + stored) % ring.Length;
            for (int i = 0; i < count; i++)
            {
                ring[at] = samples != null ? samples[i] : 0f;
                at = at + 1 == ring.Length ? 0 : at + 1;
            }
            stored += count;
        }

        void Skip(int count)
        {
            count = Math.Min(count, stored);
            readAt = (readAt + count) % ring.Length;
            stored -= count;
        }
    }
}
