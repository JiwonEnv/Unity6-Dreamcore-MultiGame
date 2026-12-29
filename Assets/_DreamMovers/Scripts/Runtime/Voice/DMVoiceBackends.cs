using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Which voice service this machine uses. Another way of packing (<see cref="IDMVoiceCodec"/>) or recording
    /// (<see cref="IDMMicSource"/>) is put in here.
    /// </summary>
    public static class DMVoiceBackends
    {
        /// <summary>Checks speak with a made-up voice (-dmfakevoice).</summary>
        public static bool IsPretend => DMArgs.Has("dmfakevoice");

        /// <summary>This machine can record right now.</summary>
        public static bool CanRecord => IsPretend || (DMMicSettings.Current.useSteam ? DMSteam.IsReady : DMMicrophones.MayRecord && DMMicrophones.Names.Length > 0);

        /// <summary>For a room or a test; null when there is none. Whoever asked disposes it.</summary>
        public static IDMVoiceBackend Open()
        {
            if (IsPretend)
            {
                return Pretend(() => Time.realtimeSinceStartupAsDouble);
            }
            if (DMMicSettings.Current.useSteam)
            {
                return DMSteam.IsReady ? new DMSteamVoiceBackend() : null;
            }
            // Also without a microphone: the others are heard all the same, and one may be plugged in later.
            return DMMicrophones.MayRecord ? Own(new DMUnityMic(DMMicSettings.Current.Rate), () => Time.realtimeSinceStartupAsDouble) : null;
        }

        /// <summary>All the same as the real thing, but for the microphone.</summary>
        public static IDMVoiceBackend Pretend(Func<double> clock) => Own(new DMToneMic(clock), clock);

        static IDMVoiceBackend Own(IDMMicSource mic, Func<double> clock)
        {
            DMMicSettings numbers = DMMicSettings.Current;
            return new DMMicVoiceBackend(mic, new DMOpusCodec(numbers.Rate, numbers.bitrate, numbers.effort), numbers, clock);
        }
    }
}
