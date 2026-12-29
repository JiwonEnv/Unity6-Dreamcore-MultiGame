using System;

namespace DreamMovers
{
    /// <summary>
    /// Records, packs and unpacks one player's voice. Sending and playing it back are somebody else's job, so another
    /// voice service only needs a new class with these members. Everything is called on the main thread.
    /// </summary>
    public interface IDMVoiceBackend : IDisposable
    {
        /// <summary>False: no voice in this room (no Steam); nobody records and nothing is sent.</summary>
        bool IsAvailable { get; }
        /// <summary>Samples per second of what <see cref="Unpack"/> writes (one channel).</summary>
        int SampleRate { get; }

        void SetRecording(bool on);

        /// <summary>The next packed piece of the own voice. Returns its length in bytes, 0 when there is none yet.</summary>
        int ReadPacked(byte[] buffer);

        /// <summary>Unpacks a received piece to samples (-1..1). Returns how many were written, 0 for a broken piece.</summary>
        /// <param name="voice">Which running voice it belongs to: every speaker, and every monster that speaks, is one.</param>
        int Unpack(ulong voice, byte[] packed, int length, float[] samples);
    }
}
