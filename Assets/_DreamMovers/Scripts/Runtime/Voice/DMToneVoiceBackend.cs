using System;

namespace DreamMovers
{
    /// <summary>
    /// A pretend microphone for tests without Steam or a second PC: while recording it "says" a steady tone. Packed as
    /// plain 16-bit samples, 20 ms a piece.
    /// </summary>
    public class DMToneVoiceBackend : IDMVoiceBackend
    {
        const int Rate = 24000;
        const int PieceSamples = Rate / 50;

        readonly Func<double> clock;
        readonly double step;
        bool recording;
        double nextPiece;
        double phase;

        /// <param name="seconds">A running clock, in seconds.</param>
        public DMToneVoiceBackend(Func<double> seconds, float hertz = 220f)
        {
            clock = seconds;
            step = 2d * Math.PI * hertz / Rate;
        }

        public bool IsAvailable => true;
        public int SampleRate => Rate;

        public void SetRecording(bool on)
        {
            if (on && !recording)
            {
                nextPiece = clock();
            }
            recording = on;
        }

        public int ReadPacked(byte[] buffer)
        {
            if (!recording || clock() < nextPiece || buffer.Length < PieceSamples * 2)
            {
                return 0;
            }
            nextPiece += 0.02d;
            for (int i = 0; i < PieceSamples; i++)
            {
                short sample = (short)(Math.Sin(phase) * 8000d);
                phase = (phase + step) % (2d * Math.PI);
                buffer[i * 2] = (byte)sample;
                buffer[i * 2 + 1] = (byte)(sample >> 8);
            }
            return PieceSamples * 2;
        }

        public int Unpack(byte[] packed, int length, float[] samples)
        {
            int count = Math.Min(Math.Min(length, packed.Length) / 2, samples.Length);
            for (int i = 0; i < count; i++)
            {
                samples[i] = (short)(packed[i * 2] | packed[i * 2 + 1] << 8) / 32768f;
            }
            return count;
        }

        public void Dispose() => recording = false;
    }
}
