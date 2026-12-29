using System;

namespace DreamMovers
{
    /// <summary>
    /// IMA ADPCM: four bits a sample, telling how far it is from the one before. Plain and quick; a quarter of the raw size.
    /// A piece begins with its first sample (two bytes) and the step size (one byte).
    /// </summary>
    public class DMAdpcmCodec : IDMVoiceCodec
    {
        const int Header = 3;
        static readonly int[] IndexSteps = { -1, -1, -1, -1, 2, 4, 6, 8 };
        static readonly int[] Steps =
        {
            7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209,
            230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499, 2749, 3024,
            3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385, 24623, 27086,
            29794, 32767
        };

        /// <summary>Goes on from the piece before, so that a loud piece does not begin with small steps.</summary>
        int packIndex;

        public int Pack(float[] samples, int count, byte[] packed)
        {
            count &= ~1;
            if (count == 0 || Header + count / 2 > packed.Length)
            {
                return 0;
            }
            int value = ToShort(samples[0]);
            packed[0] = (byte)value;
            packed[1] = (byte)(value >> 8);
            packed[2] = (byte)packIndex;
            for (int i = 0; i < count; i++)
            {
                int apart = ToShort(samples[i]) - value;
                int code = 0;
                if (apart < 0)
                {
                    code = 8;
                    apart = -apart;
                }
                int step = Steps[packIndex];
                for (int bit = 4; bit > 0; bit >>= 1, step >>= 1)
                {
                    if (apart >= step)
                    {
                        code |= bit;
                        apart -= step;
                    }
                }
                Next(code, ref value, ref packIndex);
                int at = Header + i / 2;
                packed[at] = i % 2 == 0 ? (byte)code : (byte)(packed[at] | code << 4);
            }
            return Header + count / 2;
        }

        public int Unpack(byte[] packed, int length, float[] samples)
        {
            if (length <= Header || length > packed.Length || packed[2] >= Steps.Length)
            {
                return 0;
            }
            int value = (short)(packed[0] | packed[1] << 8);
            int index = packed[2];
            int count = Math.Min((length - Header) * 2, samples.Length);
            for (int i = 0; i < count; i++)
            {
                Next(packed[Header + i / 2] >> (i % 2 * 4) & 15, ref value, ref index);
                samples[i] = value / 32768f;
            }
            return count;
        }

        /// <summary>The same step on both sides.</summary>
        static void Next(int code, ref int value, ref int index)
        {
            int step = Steps[index];
            int by = step >> 3;
            by += (code & 4) != 0 ? step : 0;
            by += (code & 2) != 0 ? step >> 1 : 0;
            by += (code & 1) != 0 ? step >> 2 : 0;
            value = Math.Clamp((code & 8) != 0 ? value - by : value + by, short.MinValue, short.MaxValue);
            index = Math.Clamp(index + IndexSteps[code & 7], 0, Steps.Length - 1);
        }

        static int ToShort(float sample) => (int)(Math.Clamp(sample, -1f, 1f) * short.MaxValue);
    }
}
