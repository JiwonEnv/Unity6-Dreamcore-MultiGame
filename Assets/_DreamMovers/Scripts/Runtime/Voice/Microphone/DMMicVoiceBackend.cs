using System;

namespace DreamMovers
{
    /// <summary>
    /// The game's own voice: takes the microphone chosen in the settings (<see cref="DMUnityMic"/>), cuts it into pieces
    /// (<see cref="DMMicCutter"/>) and packs them (<see cref="IDMVoiceCodec"/>). Needs no other program.
    /// </summary>
    public class DMMicVoiceBackend : IDMVoiceBackend
    {
        readonly IDMMicSource mic;
        readonly IDMVoiceCodec codec;
        readonly DMMicSettings settings;
        readonly Func<double> clock;
        readonly DMMicCutter cutter;
        readonly float[] raw = new float[4096];
        readonly float[] piece;
        bool recording;
        double wantedAt = double.NegativeInfinity;

        /// <param name="seconds">A running clock, in seconds.</param>
        public DMMicVoiceBackend(IDMMicSource source, IDMVoiceCodec packer, DMMicSettings numbers, Func<double> seconds)
        {
            mic = source;
            codec = packer;
            settings = numbers;
            clock = seconds;
            cutter = new DMMicCutter(settings);
            piece = new float[cutter.PieceSamples];
        }

        public bool IsAvailable => true;
        public int SampleRate => settings.Rate;

        public void SetRecording(bool on)
        {
            if (on && !recording)
            {
                if (!mic.IsOpen)
                {
                    mic.Open();
                }
                if (clock() - wantedAt > settings.tailSeconds)
                {
                    // Nothing from before the key was pressed.
                    Drop();
                }
            }
            recording = on;
        }

        public int ReadPacked(byte[] buffer)
        {
            double now = clock();
            if (recording)
            {
                wantedAt = now;
            }
            else if (now - wantedAt > settings.tailSeconds)
            {
                if (mic.IsOpen)
                {
                    Drop();
                    if (now - wantedAt > settings.keepOpenSeconds)
                    {
                        mic.Close();
                    }
                }
                return 0;
            }
            while (true)
            {
                if (cutter.Take(piece))
                {
                    return codec.Pack(piece, piece.Length, buffer);
                }
                int count = mic.Read(raw);
                if (count == 0)
                {
                    return 0;
                }
                cutter.Push(raw, count, mic.Rate);
            }
        }

        public int Unpack(ulong voice, byte[] packed, int length, float[] samples) => codec.Unpack(voice, packed, length, samples);

        void Drop()
        {
            while (mic.Read(raw) > 0)
            {
            }
            cutter.Clear();
        }

        public void Dispose() => mic.Close();
    }
}
