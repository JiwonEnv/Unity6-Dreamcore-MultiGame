using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: a sound that belongs to an object, such as a humming lamp or a ticking clock. Loops from the start, or plays
    /// once when something calls <see cref="Play"/> (the "Used" event of <see cref="DMInteractable"/>, for one).
    /// </summary>
    [DisallowMultipleComponent]
    public class DMSoundSource : MonoBehaviour
    {
        [SerializeField] DMSound sound;
        [Tooltip("켜면 처음부터 끝없이 난다. 끄면 Play를 부를 때 한 번 난다.")]
        [SerializeField] bool loop = true;

        AudioSource source;

        public bool IsPlaying => source != null && source.isPlaying;

        void OnEnable()
        {
            DMSettings.Changed += ApplyVolume;
            if (loop)
            {
                Play();
            }
        }

        void OnDisable()
        {
            DMSettings.Changed -= ApplyVolume;
            Stop();
        }

        public void Play()
        {
            if (sound == null || sound.clips.Count == 0)
            {
                return;
            }
            if (source == null)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
            }
            source.loop = loop;
            DMSoundPlayer.Prepare(source, sound);
            source.Play();
        }

        public void Stop()
        {
            if (source != null)
            {
                source.Stop();
            }
        }

        void ApplyVolume()
        {
            if (source != null && sound != null)
            {
                source.volume = sound.volume * sound.SettingsVolume;
            }
        }
    }
}
