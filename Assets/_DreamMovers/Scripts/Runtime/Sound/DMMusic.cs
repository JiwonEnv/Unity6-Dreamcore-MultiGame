using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamMovers
{
    /// <summary>The music of the place this machine is in, faded from one to the next. Which music is in the sound list.</summary>
    public class DMMusic : MonoBehaviour
    {
        const float FadeSeconds = 1.5f;

        AudioSource source;
        DMSound playing;
        float fade;

        public DMSound Playing => playing;

        void Awake()
        {
            source = new GameObject("Music").AddComponent<AudioSource>();
            source.transform.SetParent(transform, false);
            source.loop = true;
            source.playOnAwake = false;
        }

        static DMSoundCue CueFor(string scene) => scene switch
        {
            DMSession.MenuScene => DMSoundCue.MusicMenu,
            DMRoomFlow.WaitingRoomScene => DMSoundCue.MusicWaitingRoom,
            DMRoomFlow.WorkshopScene => DMSoundCue.MusicWorkshop,
            DMRoomFlow.DreamScene => DMSoundCue.MusicDream,
            _ => DMSoundCue.None
        };

        void Update()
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
                source.volume = playing.volume * playing.SettingsVolume * fade;
            }
        }
    }
}
