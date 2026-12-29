namespace DreamMovers
{
    /// <summary>
    /// Makes a piece of voice small for the network and brings it back. Pieces get lost, and monsters play old ones again.
    /// </summary>
    public interface IDMVoiceCodec
    {
        /// <summary>How many bytes it became, 0 when it does not fit.</summary>
        int Pack(float[] samples, int count, byte[] packed);

        /// <summary>How many samples came out, 0 for a broken piece.</summary>
        /// <param name="voice">Which running voice it belongs to.</param>
        int Unpack(ulong voice, byte[] packed, int length, float[] samples);
    }
}
