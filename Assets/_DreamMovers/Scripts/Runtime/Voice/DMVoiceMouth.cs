using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Where one other player's voice comes out: follows their doll (or cotton ball), gets quieter with distance and dull
    /// behind walls. Made by <see cref="DMVoiceChat"/>, one per player who has spoken.
    /// </summary>
    [RequireComponent(typeof(AudioSource), typeof(AudioLowPassFilter))]
    public class DMVoiceMouth : MonoBehaviour
    {
        const float OpenCutoff = 22000f;
        const float WallCheckSeconds = 0.2f;
        /// <summary>Most frames Unity asks for at once.</summary>
        const int LongestStretch = 8192;

        DMVoiceSettings settings;
        DMVoiceJitterBuffer buffer;
        AudioSource source;
        AudioLowPassFilter lowPass;
        Transform listener;
        float openCutoff;
        float nextWallCheck;
        bool behindWall;

        // Read by the audio thread.
        float[] mono;
        double step = 1d;
        double fraction;
        float previous;
        float next;
        volatile float gain = 1f;
        volatile bool ready;

        public ulong ClientId { get; private set; }

        /// <summary>Heard just now (for the speaking mark).</summary>
        public bool IsSpeaking => ready && buffer.Level * gain > settings.speakingLevel;

        /// <summary>0..1, how loud the player speaks right now (as this listener set their volume; 0 when muted).</summary>
        public float Loudness => IsSpeaking ? Mathf.Clamp01(buffer.Level * Mathf.Min(gain, 1f) / settings.loudLevel) : 0f;

        /// <param name="cutoff">Nothing higher than this (Hz) is heard, also without a wall between.</param>
        public static DMVoiceMouth Create(ulong clientId, DMVoiceSettings settings, int sampleRate, Transform parent, float cutoff = OpenCutoff)
        {
            var mouth = new GameObject($"Voice {clientId}", typeof(AudioSource), typeof(AudioLowPassFilter)).AddComponent<DMVoiceMouth>();
            mouth.transform.SetParent(parent, false);
            mouth.Setup(clientId, settings, sampleRate, cutoff);
            return mouth;
        }

        void Setup(ulong clientId, DMVoiceSettings voiceSettings, int sampleRate, float cutoff)
        {
            openCutoff = cutoff;
            ClientId = clientId;
            settings = voiceSettings;
            int outputRate = AudioSettings.outputSampleRate;
            buffer = new DMVoiceJitterBuffer(Mathf.RoundToInt(settings.bufferSeconds * sampleRate), Mathf.RoundToInt(settings.maxBufferSeconds * sampleRate));
            step = (double)sampleRate / outputRate;
            // Any buffer size Unity offers fits, so changing the sound device mid-game cannot cut voices short.
            mono = new float[Mathf.CeilToInt((float)(LongestStretch * step)) + 4];

            // The clip is all ones and the voice is multiplied in (OnAudioFilterRead), so Unity still does the panning
            // and the distance.
            AudioClip ones = AudioClip.Create("Voice", outputRate, 1, outputRate, false);
            var data = new float[outputRate];
            System.Array.Fill(data, 1f);
            ones.SetData(data, 0);
            source = GetComponent<AudioSource>();
            source.clip = ones;
            source.loop = true;
            source.dopplerLevel = 0f;
            source.maxDistance = settings.maxDistance;
            source.rolloffMode = AudioRolloffMode.Custom;
            source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, settings.falloff);
            lowPass = GetComponent<AudioLowPassFilter>();
            lowPass.cutoffFrequency = openCutoff;
            ready = true;
            source.Play();
        }

        public void Hear(ushort sequence, float[] samples, int count) => buffer.Push(sequence, samples, count);

        /// <param name="position">Null: the player is nowhere in the scene (still choosing a character), heard evenly.</param>
        public void Follow(Vector3? position, float volume)
        {
            gain = volume;
            source.spatialBlend = position.HasValue ? 1f : 0f;
            if (position.HasValue)
            {
                transform.position = position.Value;
            }
            if (Time.unscaledTime >= nextWallCheck)
            {
                nextWallCheck = Time.unscaledTime + WallCheckSeconds;
                behindWall = settings.muffleBehindWalls && position.HasValue && HasWallBetween(position.Value);
            }
            float cutoff = behindWall ? Mathf.Min(settings.muffledCutoff, openCutoff) : openCutoff;
            lowPass.cutoffFrequency = Mathf.Lerp(lowPass.cutoffFrequency, cutoff, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
        }

        bool HasWallBetween(Vector3 from)
        {
            if (listener == null || !listener.gameObject.activeInHierarchy)
            {
                var found = FindFirstObjectByType<AudioListener>();
                listener = found != null ? found.transform : null;
            }
            // Items and dolls do not muffle, only what never moves.
            return listener != null && Physics.Linecast(from, listener.position, out RaycastHit hit, settings.wallMask, QueryTriggerInteraction.Ignore)
                && hit.rigidbody == null && !(hit.collider is CharacterController);
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (!ready)
            {
                System.Array.Clear(data, 0, data.Length);
                return;
            }
            int frames = data.Length / channels;
            // How many new samples this stretch crosses at the voice's own rate.
            int need = Mathf.Min((int)(fraction + frames * step), mono.Length);
            buffer.Read(mono, 0, need);
            int at = 0;
            float loud = gain;
            for (int i = 0; i < frames; i++)
            {
                fraction += step;
                while (fraction >= 1d)
                {
                    fraction -= 1d;
                    previous = next;
                    next = at < need ? mono[at++] : 0f;
                }
                float sample = Mathf.Clamp((previous + (next - previous) * (float)fraction) * loud, -1f, 1f);
                for (int c = 0; c < channels; c++)
                {
                    data[i * channels + c] *= sample;
                }
            }
        }

        void OnDestroy()
        {
            ready = false;
            if (source != null && source.clip != null)
            {
                Destroy(source.clip);
            }
        }
    }
}
