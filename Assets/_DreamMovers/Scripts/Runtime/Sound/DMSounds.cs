using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The one door to sound for the rest of the game: "this moment happened here". Only for ears; what monsters hear is
    /// <see cref="DMNoise"/>. Moments every machine sees for itself (footsteps, a synced state) are played with
    /// <see cref="Play"/> on each; moments only the server knows go out with <see cref="PlayForEveryone"/>.
    /// </summary>
    public static class DMSounds
    {
        static DMSoundPlayer player;
        static DMSoundList list;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            player = null;
            list = null;
            Heard = null;
        }

        /// <summary>One started on this machine near enough to be heard: which, and where (for a flat one the place means nothing).</summary>
        public static event System.Action<DMSound, Vector3> Heard;

        public static void TellHeard(DMSound sound, Vector3 position) => Heard?.Invoke(sound, position);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() => _ = Player;

        public static DMSoundList List
        {
            get
            {
                if (list == null)
                {
                    list = Resources.Load<DMSoundList>(DMSoundList.ResourceName);
                    if (list == null)
                    {
                        Debug.LogWarning("[DreamMovers] no sound list in Resources (Dream Movers > Create Missing Game Data): the game is silent");
                        list = ScriptableObject.CreateInstance<DMSoundList>();
                    }
                }
                return list;
            }
        }

        public static DMSoundPlayer Player
        {
            get
            {
                if (player == null && Application.isPlaying)
                {
                    player = DMSoundPlayer.Create();
                }
                return player;
            }
        }

        /// <summary>On this machine only.</summary>
        /// <param name="loudness">0..1, on top of the sound's own volume.</param>
        public static void Play(DMSoundCue cue, Vector3 position, float loudness = 1f)
        {
            if (cue != DMSoundCue.None && Player != null)
            {
                Player.Play(List.Find(cue), position, loudness);
            }
        }

        /// <summary>On this machine only, for sounds with no place (screens, results).</summary>
        public static void Play(DMSoundCue cue) => Play(cue, Vector3.zero);

        /// <summary>Server: on every machine in the room. Ignored on clients.</summary>
        public static void PlayForEveryone(DMSoundCue cue, Vector3 position, float loudness = 1f)
        {
            if (cue != DMSoundCue.None)
            {
                DMRoundEffects.Sound(cue, position, loudness);
            }
        }
    }
}
