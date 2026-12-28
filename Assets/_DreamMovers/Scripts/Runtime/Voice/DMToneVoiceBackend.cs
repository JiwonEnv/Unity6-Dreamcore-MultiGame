using System;

namespace DreamMovers
{
    /// <summary>
    /// A pretend microphone for tests without Steam or a second PC: while recording it babbles vowels, near enough to a
    /// voice to pass for speech (<see cref="IDMSpeechDetector"/>). Packed as plain 16-bit samples, 20 ms a piece.
    /// </summary>
    public class DMToneVoiceBackend : IDMVoiceBackend
    {
        const int Rate = 24000;
        const int PieceSamples = Rate / 50;

        readonly Func<double> clock;
        /// <summary>Where the mouth rings for a, i, o and e (Hz).</summary>
        static readonly (double Low, double High)[] Vowels = { (730d, 1090d), (300d, 2300d), (500d, 900d), (450d, 1900d) };
        const double VowelsPerSecond = 4d;
        const double Loudness = 0.22d;

        readonly double pitch;
        readonly Ring low = new Ring(90d);
        readonly Ring high = new Ring(120d);
        double said;
        bool recording;
        double nextPiece;
        double phase;

        /// <param name="seconds">A running clock, in seconds.</param>
        public DMToneVoiceBackend(Func<double> seconds, float hertz = 130f)
        {
            clock = seconds;
            pitch = hertz;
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
                short sample = (short)(Math.Clamp(NextSample(), -1d, 1d) * short.MaxValue);
                buffer[i * 2] = (byte)sample;
                buffer[i * 2 + 1] = (byte)(sample >> 8);
            }
            return PieceSamples * 2;
        }

        double NextSample()
        {
            said += 1d / Rate;
            // The pitch wanders as it does in a sentence.
            phase += pitch * (1d + 0.2d * Math.Sin(2d * Math.PI * 0.7d * said)) / Rate;
            double push = phase >= 1d ? 1d : 0d;
            phase -= push;
            double at = said * VowelsPerSecond;
            (double Low, double High) vowel = Vowels[(int)at % Vowels.Length];
            return (low.Next(push, vowel.Low) + high.Next(push, vowel.High)) * (0.35d + 0.65d * Math.Sin(Math.PI * (at % 1d))) * Loudness;
        }

        /// <summary>One hollow of the mouth: rings at its own pitch each time it is pushed.</summary>
        class Ring
        {
            readonly double fade;
            double last;
            double before;

            public Ring(double width) => fade = Math.Exp(-Math.PI * width / Rate);

            public double Next(double push, double hertz)
            {
                double now = push + 2d * fade * Math.Cos(2d * Math.PI * hertz / Rate) * last - fade * fade * before;
                before = last;
                last = now;
                return now;
            }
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
