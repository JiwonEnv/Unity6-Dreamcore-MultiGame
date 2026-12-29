using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace DreamMovers.Tests
{
    /// <summary>From the microphone to the packed piece and back. No test turns a real microphone on.</summary>
    public class DMMicrophoneTests
    {
        static float[] Wave(int rate, float hertz, float loud, float seconds) =>
            Enumerable.Range(0, (int)(rate * seconds)).Select(i => loud * Mathf.Sin(2f * Mathf.PI * hertz * i / rate)).ToArray();

        static float Loudness(float[] samples, int from, int count) => Mathf.Sqrt(samples.Skip(from).Take(count).Sum(s => s * s) / count);

        [Test]
        public void APieceComesBackAlmostTheSameOnItsOwn()
        {
            const int count = 320;
            float[] said = Wave(16000, 200f, 0.3f, 1f).Zip(Wave(16000, 1700f, 0.1f, 1f), (low, high) => low + high).Take(count).ToArray();
            var packer = new DMAdpcmCodec();
            var packed = new byte[4096];
            // The second time, as in the middle of talking.
            packer.Pack(said, count, packed);
            int length = packer.Pack(said, count, packed);
            Assert.AreEqual(count / 2f, length, 4f, "four bits a sample");
            var heard = new float[4096];
            Assert.AreEqual(count, new DMAdpcmCodec().Unpack(packed, length, heard), "by one who heard nothing before");
            float off = Loudness(said.Zip(heard, (a, b) => a - b).ToArray(), 0, count);
            Assert.Less(off, Loudness(said, 0, count) * 0.1f, "20 dB under the voice");
            packed[2] = 200;
            Assert.AreEqual(0, new DMAdpcmCodec().Unpack(packed, length, heard), "a broken piece");
        }

        [TestCase(48000, 1000f, 1f)]
        [TestCase(44100, 3000f, 1f)]
        [TestCase(48000, 11000f, 0f)]
        [TestCase(8000, 1000f, 1f)]
        public void AnotherRateKeepsVoicesAndNoWhistles(int from, float hertz, float left)
        {
            const int to = 16000;
            float[] wave = Wave(from, hertz, 0.5f, 1f);
            var turned = new float[to * 2];
            var part = new float[to];
            var resampler = new DMResampler(from, to);
            int made = 0;
            for (int at = 0, size = 700; at < wave.Length; at += size, size = size % 900 + 211)
            {
                float[] piece = wave.Skip(at).Take(size).ToArray();
                int count = resampler.Run(piece, piece.Length, part);
                Array.Copy(part, 0, turned, made, count);
                made += count;
            }
            Assert.AreEqual(to, made, to * 0.01f);
            Assert.AreEqual(left, Loudness(turned, 1000, 12000) / Loudness(wave, 1000, 6000), 0.03f);
        }

        [Test]
        public void SilenceIsNotSent()
        {
            DMMicSettings settings = DMMicSettings.Current;
            var cutter = new DMMicCutter(settings);
            var piece = new float[cutter.PieceSamples];
            int Pieces(float[] samples)
            {
                int taken = 0;
                for (int at = 0; at < samples.Length; at += 480)
                {
                    float[] part = samples.Skip(at).Take(480).ToArray();
                    cutter.Push(part, part.Length, 48000);
                    while (cutter.Take(piece))
                    {
                        taken++;
                    }
                }
                return taken;
            }
            Assert.AreEqual(0, Pieces(Wave(48000, 300f, settings.quietBelow * 0.7f, 1f)), "a fan");
            Assert.AreEqual(50, Pieces(Wave(48000, 300f, 0.1f, 1f)), 3);
            Assert.AreEqual(settings.quietAfter / settings.pieceSeconds, Pieces(new float[48000]), 2f, "the end of the word, then nothing");
        }

        [Test]
        public void TheKeyBeginsAndEndsIt()
        {
            var clock = new Clock();
            var mic = new DMToneMic(() => clock.Now);
            DMMicSettings settings = DMMicSettings.Current;
            var backend = new DMMicVoiceBackend(mic, new DMAdpcmCodec(), settings, () => clock.Now);
            var packed = new byte[1000];
            int bytes = 0;
            int Talk(float seconds)
            {
                int pieces = 0;
                bytes = 0;
                for (float past = 0f; past < seconds; past += 0.016f)
                {
                    clock.Now += 0.016d;
                    for (int length = backend.ReadPacked(packed); length > 0; length = backend.ReadPacked(packed))
                    {
                        pieces++;
                        bytes += length;
                    }
                }
                return pieces;
            }
            Assert.AreEqual(0, Talk(1f));
            Assert.IsFalse(mic.IsOpen, "nobody has spoken: the microphone is off");
            backend.SetRecording(true);
            Assert.AreEqual(50, Talk(1f), 4);
            Debug.Log($"[DMMic] {bytes * 8 / 1000f:0.0} kbit/s while talking");
            Assert.Less(bytes, 9000, "a second of talking");
            backend.SetRecording(false);
            Assert.AreEqual(settings.tailSeconds / settings.pieceSeconds, Talk(1f), 3f, "the last word");
            Assert.IsTrue(mic.IsOpen, "ready for the next word");
            Talk(settings.keepOpenSeconds);
            Assert.IsFalse(mic.IsOpen, "and off after a while");
        }

        [Test]
        public void TheChosenOneOrTheDefault()
        {
            try
            {
                DMMicrophones.Pretend = new[] { "Desk", "Headset" };
                Assert.AreEqual("Headset", DMMicrophones.Pick("Headset"));
                Assert.AreEqual("Desk", DMMicrophones.Pick(string.Empty));
                Assert.AreEqual("Desk", DMMicrophones.Pick("Unplugged"));
            }
            finally
            {
                DMMicrophones.Pretend = null;
            }
            Assert.AreEqual("Microphone(A very long name of a thing)", DMMicrophones.FullName("Microphone (A very long name of", new[] { "Other", "Microphone(A very long name of a thing)" }));
            Assert.IsFalse(DMMicrophones.MayRecord, "tests leave the real one off");
            Debug.Log($"[DMMic] {DMMicrophones.Names.Length} microphones, Windows' choice {(DMMicrophones.DefaultName != null ? "found" : "not found")}");
            if (DMMicrophones.Names.Length > 0)
            {
                Assert.IsNotNull(DMMicrophones.DefaultName, "Windows' choice is one of them");
            }
        }

        class Clock
        {
            public double Now;
        }
    }
}
