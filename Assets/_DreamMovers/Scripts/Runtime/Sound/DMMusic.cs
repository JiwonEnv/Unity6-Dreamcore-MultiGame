using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamMovers
{
    /// <summary>
    /// The music of the place this machine is in, faded from one to the next, and the chase music that comes in over it when
    /// a monster is after someone near (<see cref="DMTension"/>). Which music is in the sound list.
    /// </summary>
    public class DMMusic : MonoBehaviour
    {
        const float FadeSeconds = 1.5f;

        readonly DMTension tension = new DMTension();
        AudioSource source;
        AudioSource chase;
        DMSound playing;
        float fade;

        public DMSound Playing => playing;
        /// <summary>How loud the chase music is, 0..1 of its own volume.</summary>
        public float Tension => tension.Level;

        void Awake()
        {
            source = NewSource("Music");
            chase = NewSource("Chase Music");
        }

        AudioSource NewSource(string name)
        {
            var made = new GameObject(name).AddComponent<AudioSource>();
            made.transform.SetParent(transform, false);
            made.loop = true;
            made.playOnAwake = false;
            return made;
        }

        static DMSoundCue CueFor(string scene) => scene switch
        {
            DMSession.MenuScene => DMSoundCue.MusicMenu,
            DMRoomFlow.WaitingRoomScene => DMSoundCue.MusicWaitingRoom,
            DMRoomFlow.WorkshopScene => DMSoundCue.MusicWorkshop,
            _ when DMGameMode.Instance != null => DMSoundCue.MusicDream,
            _ => DMSoundCue.None
        };

        void Update()
        {
            DMTension.Settings settings = DMSounds.List.Tension;
            tension.Update(settings, Time.unscaledDeltaTime);
            PlayPlace(1f - tension.Level * settings.duck);
            PlayChase();
        }

        void PlayPlace(float loudness)
        {
            DMSound wanted = DMSounds.List.Find(CueFor(SceneManager.GetActiveScene().name));
            bool same = wanted == playing;
            fade = Mathf.MoveTowards(fade, same ? 1f : 0f, Time.unscaledDeltaTime / FadeSeconds);
            if (!same && (fade <= 0f || playing == null))
            {
                playing = wanted;
                fade = 0f;
                source.Stop();
                if (playing != null && playing.clips.Count > 0)
                {
                    DMSoundPlayer.Prepare(source, playing);
                    source.Play();
                }
            }
            if (playing != null)
            {
                source.volume = playing.volume * playing.SettingsVolume * fade * loudness;
            }
        }

        void PlayChase()
        {
            DMSound sound = DMSounds.List.Find(DMSoundCue.MusicChase);
            if (tension.Level <= 0f || sound == null || sound.clips.Count == 0)
            {
                if (chase.isPlaying)
                {
                    chase.Stop();
                }
                return;
            }
            if (!chase.isPlaying)
            {
                DMSoundPlayer.Prepare(chase, sound);
                chase.Play();
            }
            chase.volume = sound.volume * sound.SettingsVolume * tension.Level;
        }
    }
}
