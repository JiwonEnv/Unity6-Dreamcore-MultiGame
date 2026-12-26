using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Plays one-shot sounds through a fixed set of audio sources that are reused, so a crash of antiques makes no
    /// garbage and cannot drown the game in voices. Lives across scenes. Use it through <see cref="DMSounds"/>.
    /// </summary>
    public class DMSoundPlayer : MonoBehaviour
    {
        const int Voices = 24;

        readonly AudioSource[] sources = new AudioSource[Voices];
        /// <summary>What each source plays (or played last).</summary>
        readonly DMSound[] playing = new DMSound[Voices];
        readonly Dictionary<DMSound, float> lastPlayed = new Dictionary<DMSound, float>();
        Transform listener;

        /// <summary>Sounds started since the game began (tests).</summary>
        public int Started { get; private set; }

        public static DMSoundPlayer Create()
        {
            var holder = new GameObject("Sounds");
            DontDestroyOnLoad(holder);
            holder.AddComponent<DMMusic>();
            return holder.AddComponent<DMSoundPlayer>();
        }

        void Awake()
        {
            for (int i = 0; i < Voices; i++)
            {
                var source = new GameObject($"Voice {i}").AddComponent<AudioSource>();
                source.transform.SetParent(transform, false);
                source.playOnAwake = false;
                sources[i] = source;
            }
        }

        /// <summary>Sets a source up to sound like the asset says, wherever it is (also for <see cref="DMSoundSource"/>).</summary>
        public static void Prepare(AudioSource source, DMSound sound)
        {
            source.clip = sound.AnyClip;
            source.pitch = Random.Range(sound.pitch.x, sound.pitch.y);
            source.spatialBlend = sound.flat ? 0f : 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = sound.fullUntil;
            source.maxDistance = sound.silentFrom;
            source.dopplerLevel = 0f;
            source.volume = sound.volume * sound.SettingsVolume;
        }

        public void Play(DMSound sound, Vector3 position, float loudness)
        {
            if (sound == null || sound.clips.Count == 0 || loudness <= 0f)
            {
                return;
            }
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(sound, out float last) && now - last < sound.gapSeconds)
            {
                return;
            }
            if (!sound.flat && !IsHeard(position, sound.silentFrom))
            {
                return;
            }
            // Told even when all voices are taken: it can still be read.
            DMSounds.TellHeard(sound, position);
            int free = -1;
            int same = 0;
            for (int i = 0; i < Voices; i++)
            {
                if (!sources[i].isPlaying)
                {
                    free = free < 0 ? i : free;
                }
                else if (playing[i] == sound)
                {
                    same++;
                }
            }
            if (free < 0 || same >= sound.atOnce)
            {
                return;
            }
            AudioSource source = sources[free];
            source.transform.position = position;
            Prepare(source, sound);
            source.volume *= Mathf.Clamp01(loudness);
            source.Play();
            playing[free] = sound;
            lastPlayed[sound] = now;
            Started++;
        }

        /// <summary>Too far away to be heard is not worth a voice.</summary>
        bool IsHeard(Vector3 position, float distance)
        {
            if (listener == null || !listener.gameObject.activeInHierarchy)
            {
                var found = FindFirstObjectByType<AudioListener>();
                listener = found != null ? found.transform : null;
            }
            return listener != null && (listener.position - position).sqrMagnitude < distance * distance;
        }
    }
}
