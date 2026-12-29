namespace DreamMovers
{
    /// <summary>
    /// Makes a piece of voice small for the network and brings it back. Each packed piece has to stand on its own: pieces
    /// get lost, one unpacker serves all speakers, and monsters play old pieces again.
    /// </summary>
    public interface IDMVoiceCodec
    {
        /// <summary>How many bytes it became, 0 when it does not fit.</summary>
        int Pack(float[] samples, int count, byte[] packed);

        /// <summary>How many samples came out, 0 for a broken piece.</summary>
        int Unpack(byte[] packed, int length, float[] samples);
    }
}
