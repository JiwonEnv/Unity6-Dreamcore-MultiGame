using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Tries the own microphone out: the player hears themself as the others would (packed and unpacked, at the volume set),
    /// and nobody else hears it. In a room with voice the
    /// room's <see cref="DMVoiceChat"/> is recording already and hands its pieces over; anywhere else this records itself.
    /// </summary>
    public class DMMicTest
    {
        const int LargestPiece = 1000;
        /// <summary>Nothing came for this long: it is quiet (silence is not sent).</summary>
        const float QuietAfter = 0.15f;

        readonly byte[] packed = new byte[LargestPiece];
        DMVoiceChat room;
        IDMVoiceBackend own;
        float[] samples;
        float[] louder;
        DMVoiceMouth mouth;
        ushort number;
        float loudness;
        float heardAt = float.NegativeInfinity;

        public bool IsOn { get; private set; }

        /// <summary>There is something to try.</summary>
        public static bool CanStart => InRoom || DMVoiceBackends.CanRecord;

        static bool InRoom => DMVoiceChat.Instance != null && DMVoiceChat.Instance.IsOn;

        /// <summary>How loud it is right now (RMS, 0..1), with the own volume of the settings.</summary>
        public float Loudness => IsOn && Time.unscaledTime - heardAt < QuietAfter ? loudness : 0f;

        /// <param name="with">Records with this instead (tests, pictures).</param>
        public void Start(IDMVoiceBackend with = null)
        {
            Stop();
            if (with == null && InRoom)
            {
                room = DMVoiceChat.Instance;
                room.Test = this;
            }
            else
            {
                own = with ?? DMVoiceBackends.Open();
                if (own == null)
                {
                    return;
                }
                samples = new float[own.SampleRate];
                own.SetRecording(true);
            }
            int rate = own != null ? own.SampleRate : room.SampleRate;
            louder = new float[rate];
            mouth = DMVoiceMouth.Create(0, DMMicSettings.Current.heardWith, rate, null);
            IsOn = true;
        }

        public void Stop()
        {
            if (room != null)
            {
                room.Test = null;
            }
            room = null;
            own?.Dispose();
            own = null;
            if (mouth != null)
            {
                UnityEngine.Object.Destroy(mouth.gameObject);
            }
            mouth = null;
            IsOn = false;
            heardAt = float.NegativeInfinity;
        }

        /// <summary>Every frame while it is on.</summary>
        public void Tick()
        {
            if (mouth != null)
            {
                mouth.Follow(null, 1f);
            }
            if (own == null)
            {
                if (IsOn && (room == null || !room.IsOn))
                {
                    // The room is gone.
                    Stop();
                }
                return;
            }
            for (int length = own.ReadPacked(packed); length > 0; length = own.ReadPacked(packed))
            {
                int count = own.Unpack(0, packed, length, samples);
                Hear(samples, count, DMSettings.Current.micVolume);
            }
        }

        /// <summary>A piece of the own voice.</summary>
        public void Hear(float[] piece, int count, float volume)
        {
            if (count <= 0)
            {
                return;
            }
            float sum = 0f;
            count = Mathf.Min(count, louder.Length);
            for (int i = 0; i < count; i++)
            {
                louder[i] = piece[i] * volume;
                sum += louder[i] * louder[i];
            }
            loudness = Mathf.Sqrt(sum / count);
            heardAt = Time.unscaledTime;
            if (mouth != null)
            {
                mouth.Hear(++number, louder, count);
            }
        }
    }
}
