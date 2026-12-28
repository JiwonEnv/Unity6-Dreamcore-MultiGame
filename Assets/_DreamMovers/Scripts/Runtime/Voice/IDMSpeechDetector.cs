using System;

namespace DreamMovers
{
    /// <summary>
    /// Tells words from breath, keys and knocks. Another way of telling only needs a new class with these members. Main
    /// thread only.
    /// </summary>
    public interface IDMSpeechDetector : IDisposable
    {
        /// <summary>How many seconds of speech there are in the next samples (-1..1, one channel) of this speaker.</summary>
        float SpeechIn(ulong speaker, float[] samples, int count, int sampleRate);

        /// <summary>What comes next from this speaker has nothing to do with what came before.</summary>
        void Forget(ulong speaker);
    }
}
