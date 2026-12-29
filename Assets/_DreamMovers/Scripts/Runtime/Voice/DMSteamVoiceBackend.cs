using System;
using System.IO;
using Steamworks;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Steam's own voice (free with Steam): it records the microphone chosen in Steam's settings, drops silence and packs
    /// the rest. Needs a running Steam client.
    /// </summary>
    public class DMSteamVoiceBackend : IDMVoiceBackend
    {
        readonly MemoryStream packedOut = new MemoryStream(8 * 1024);
        readonly MemoryStream packedIn = new MemoryStream(8 * 1024);
        readonly MemoryStream unpacked = new MemoryStream(64 * 1024);

        public DMSteamVoiceBackend()
        {
            if (IsAvailable)
            {
                SampleRate = (int)SteamUser.OptimalSampleRate;
                SteamUser.SampleRate = (uint)SampleRate;
            }
        }

        public bool IsAvailable => DMSteam.IsReady;
        public int SampleRate { get; } = 24000;

        public void SetRecording(bool on)
        {
            if (IsAvailable && SteamUser.VoiceRecord != on)
            {
                SteamUser.VoiceRecord = on;
            }
        }

        public int ReadPacked(byte[] buffer)
        {
            if (!IsAvailable || !SteamUser.HasVoiceData)
            {
                return 0;
            }
            packedOut.SetLength(0);
            int length = SteamUser.ReadVoiceData(packedOut);
            if (length <= 0)
            {
                return 0;
            }
            if (length > buffer.Length)
            {
                // Only after a long hitch: what piled up is too late to be worth hearing.
                return 0;
            }
            packedOut.Position = 0;
            return packedOut.Read(buffer, 0, length);
        }

        public int Unpack(ulong voice, byte[] packed, int length, float[] samples)
        {
            if (!IsAvailable || length <= 0)
            {
                return 0;
            }
            packedIn.SetLength(0);
            packedIn.Write(packed, 0, length);
            packedIn.Position = 0;
            unpacked.SetLength(0);
            int bytes;
            try
            {
                bytes = SteamUser.DecompressVoice(packedIn, length, unpacked);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[DreamMovers] a voice piece could not be unpacked: {e.Message}");
                return 0;
            }
            byte[] raw = unpacked.GetBuffer();
            int count = Math.Min(Math.Min(bytes, (int)unpacked.Length) / 2, samples.Length);
            for (int i = 0; i < count; i++)
            {
                samples[i] = (short)(raw[i * 2] | raw[i * 2 + 1] << 8) / 32768f;
            }
            return count;
        }

        public void Dispose()
        {
            SetRecording(false);
            packedOut.Dispose();
            packedIn.Dispose();
            unpacked.Dispose();
        }
    }
}
