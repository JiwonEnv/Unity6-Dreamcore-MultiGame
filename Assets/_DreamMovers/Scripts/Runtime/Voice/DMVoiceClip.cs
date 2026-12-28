using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>A few words one player said, kept in memory only (<see cref="DMVoiceMemory"/>).</summary>
    public class DMVoiceClip
    {
        /// <summary>A gap shorter than this (seconds) is the network's, not the speaker's.</summary>
        const float Jitter = 0.15f;

        readonly List<DMVoicePiece> pieces = new List<DMVoicePiece>();
        float spoken;
        float loudness;
        float words;

        public DMVoiceClip(ulong speaker, float startedAt, DMVoiceMoment moment = DMVoiceMoment.None)
        {
            Moment = moment;
            Speaker = speaker;
            StartedAt = startedAt;
            EndedAt = startedAt;
        }

        public ulong Speaker { get; }
        /// <summary>What was going on when they began.</summary>
        public DMVoiceMoment Moment { get; }
        public float StartedAt { get; }
        public float EndedAt { get; private set; }
        public float Seconds => EndedAt - StartedAt;
        /// <summary>How loud it is on the whole (RMS).</summary>
        public float Level => spoken > 0f ? loudness / spoken : 0f;
        /// <summary>Somebody listened for words in it; without that, what is loud enough counts as words.</summary>
        public bool WasListenedTo { get; private set; }
        /// <summary>How long there were words in it (seconds).</summary>
        public float Words => words;
        /// <summary>How much of it is words (0..1).</summary>
        public float WordShare => spoken > 0f ? words / spoken : 0f;
        public IReadOnlyList<DMVoicePiece> Pieces => pieces;

        public void Add(byte[] packed, int length, byte micVolume, float now, float seconds, float level, float? wordSeconds = null)
        {
            // Pieces come in uneven bursts: said back, they follow each other as they were spoken.
            float at = now - EndedAt > Jitter ? now : EndedAt;
            var copy = new byte[length];
            System.Array.Copy(packed, copy, length);
            pieces.Add(new DMVoicePiece(copy, micVolume, at - StartedAt));
            spoken += seconds;
            loudness += level * seconds;
            if (wordSeconds.HasValue)
            {
                WasListenedTo = true;
                words += wordSeconds.Value;
            }
            EndedAt = at + seconds;
        }
    }
}
