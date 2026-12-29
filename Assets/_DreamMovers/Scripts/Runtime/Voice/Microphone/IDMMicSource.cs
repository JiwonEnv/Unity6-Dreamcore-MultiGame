namespace DreamMovers
{
    /// <summary>Where the sound of a microphone comes from: a real one, or a pretend one for checks. Main thread only.</summary>
    public interface IDMMicSource
    {
        /// <summary>Samples per second (one channel); may change when it is opened.</summary>
        int Rate { get; }
        bool IsOpen { get; }

        void Open();
        void Close();

        /// <summary>What came in since the last time. How many samples, 0 when there is nothing new.</summary>
        int Read(float[] into);
    }
}
