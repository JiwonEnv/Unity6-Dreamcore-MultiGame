using System;
using System.Collections.Generic;
using Concentus;
using Concentus.Enums;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Opus, what most voice chats use, in C# (Concentus, see ThirdParty). It leans on the piece before, so every voice has
    /// its own unpacker; one that begins in the middle or misses a piece is right again after a moment.
    /// </summary>
    public class DMOpusCodec : IDMVoiceCodec
    {
        readonly int rate;
        readonly IOpusEncoder encoder;
        readonly Dictionary<ulong, IOpusDecoder> decoders = new Dictionary<ulong, IOpusDecoder>();

        /// <param name="bitrate">Bits a second while talking.</param>
        /// <param name="effort">0..10: more sounds a little better and takes the processor longer.</param>
        public DMOpusCodec(int sampleRate, int bitrate, int effort)
        {
            rate = sampleRate;
            // The C# one on every machine, not whatever opus.dll lies around.
            OpusCodecFactory.AttemptToUseNativeLibrary = false;
            encoder = OpusCodecFactory.CreateEncoder(rate, 1, OpusApplication.OPUS_APPLICATION_VOIP);
            encoder.SignalType = OpusSignal.OPUS_SIGNAL_VOICE;
            encoder.Bitrate = bitrate;
            encoder.Complexity = effort;
        }

        public int Pack(float[] samples, int count, byte[] packed)
        {
            try
            {
                return encoder.Encode(samples.AsSpan(0, count), count, packed, packed.Length);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[DreamMovers] a voice piece could not be packed: {e.Message}");
                return 0;
            }
        }

        public int Unpack(ulong voice, byte[] packed, int length, float[] samples)
        {
            if (length <= 0 || length > packed.Length)
            {
                return 0;
            }
            if (!decoders.TryGetValue(voice, out IOpusDecoder decoder))
            {
                decoder = OpusCodecFactory.CreateDecoder(rate, 1);
                decoders.Add(voice, decoder);
            }
            try
            {
                return decoder.Decode(packed.AsSpan(0, length), samples, samples.Length);
            }
            catch (Exception e)
            {
                // From another machine: it may be anything.
                Debug.LogWarning($"[DreamMovers] a voice piece could not be unpacked: {e.Message}");
                return 0;
            }
        }
    }
}
