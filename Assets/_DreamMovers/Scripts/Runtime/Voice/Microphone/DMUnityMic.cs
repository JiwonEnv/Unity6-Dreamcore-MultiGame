using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DreamMovers
{
    /// <summary>
    /// The real microphone chosen in the settings. Changes over by itself when another one is chosen, when it is unplugged,
    /// and when Windows' default changes.
    /// </summary>
    public class DMUnityMic : IDMMicSource
    {
        const int LoopSeconds = 1;
        const float LookAgainSeconds = 1f;

        readonly int wantedRate;
        AudioClip clip;
        string device;
        int readAt;
        float lookAgainAt;

        public DMUnityMic(int rate) => wantedRate = rate;

        public int Rate => clip != null ? clip.frequency : wantedRate;
        public bool IsOpen { get; private set; }

        public void Open()
        {
            IsOpen = true;
            Begin();
        }

        public void Close()
        {
            IsOpen = false;
            End();
        }

        void Begin()
        {
            End();
            lookAgainAt = Time.unscaledTime + LookAgainSeconds;
            device = DMMicrophones.Pick(DMSettings.Current.microphone);
            if (DMMicrophones.Names.Length == 0)
            {
                return;
            }
            Microphone.GetDeviceCaps(device, out int least, out int most);
            // Both 0: it takes any.
            int rate = most > 0 ? Mathf.Clamp(wantedRate, least, most) : wantedRate;
            clip = Microphone.Start(device, true, LoopSeconds, rate);
            readAt = 0;
            if (clip == null)
            {
                Debug.LogWarning("[DreamMovers] the microphone did not start; trying again");
            }
        }

        void End()
        {
            if (clip != null)
            {
                Microphone.End(device);
                Object.Destroy(clip);
                clip = null;
            }
        }

        public int Read(float[] into)
        {
            if (!IsOpen)
            {
                return 0;
            }
            if (Time.unscaledTime >= lookAgainAt)
            {
                lookAgainAt = Time.unscaledTime + LookAgainSeconds;
                if (clip == null || !Microphone.IsRecording(device) || DMMicrophones.Pick(DMSettings.Current.microphone) != device)
                {
                    Begin();
                }
            }
            if (clip == null)
            {
                return 0;
            }
            int now = Microphone.GetPosition(device);
            // Up to the end of the loop; the rest is read the next time.
            int count = Math.Min(now >= readAt ? now - readAt : clip.samples - readAt, into.Length);
            if (count <= 0 || !clip.GetData(into.AsSpan(0, count), readAt))
            {
                return 0;
            }
            readAt = (readAt + count) % clip.samples;
            return count;
        }
    }
}
