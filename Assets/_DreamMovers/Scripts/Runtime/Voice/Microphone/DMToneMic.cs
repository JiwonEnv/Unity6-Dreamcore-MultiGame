using System;

namespace DreamMovers
{
    /// <summary>
    /// A pretend microphone for tests without Steam or a second PC: while open it babbles vowels, near enough to a
    /// voice to pass for speech (<see cref="IDMSpeechDetector"/>).
    /// </summary>
    public class DMToneMic : IDMMicSource
    {
        const int Speed = 24000;

        readonly Func<double> clock;
        /// <summary>Where the mouth rings for a, i, o and e (Hz).</summary>
        static readonly (double Low, double High)[] Vowels = { (730d, 1090d), (300d, 2300d), (500d, 900d), (450d, 1900d) };
        const double VowelsPerSecond = 4d;
        const double Loudness = 0.22d;

        readonly double pitch;
        readonly Ring low = new Ring(90d);
        readonly Ring high = new Ring(120d);
        double said;
        double readUntil;
        double phase;

        /// <param name="seconds">A running clock, in seconds.</param>
        public DMToneMic(Func<double> seconds, float hertz = 130f)
        {
            clock = seconds;
            pitch = hertz;
        }

        public int Rate => Speed;
        public bool IsOpen { get; private set; }

        public void Open()
        {
            IsOpen = true;
            readUntil = clock();
        }

        public void Close() => IsOpen = false;

        public int Read(float[] into)
        {
            int count = IsOpen ? Math.Min((int)((clock() - readUntil) * Speed), into.Length) : 0;
            for (int i = 0; i < count; i++)
            {
                into[i] = (float)Math.Clamp(NextSample(), -1d, 1d);
            }
            readUntil += (double)count / Speed;
            return count;
        }

        double NextSample()
        {
            said += 1d / Speed;
            // The pitch wanders as it does in a sentence.
            phase += pitch * (1d + 0.2d * Math.Sin(2d * Math.PI * 0.7d * said)) / Speed;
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

            public Ring(double width) => fade = Math.Exp(-Math.PI * width / Speed);

            public double Next(double push, double hertz)
            {
                double now = push + 2d * fade * Math.Cos(2d * Math.PI * hertz / Speed) * last - fade * fade * before;
                before = last;
                last = now;
                return now;
            }
        }
    }
}
