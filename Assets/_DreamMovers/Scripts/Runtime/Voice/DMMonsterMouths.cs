using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Where the voices monsters took come out, on each machine: at the monster, clear for a moment and then as if through cotton.</summary>
    public class DMMonsterMouths
    {
        /// <summary>Quiet for this long (seconds): what comes next is said anew.</summary>
        const float AnewAfter = 1f;

        /// <summary>When a monster began to speak and when it was last heard.</summary>
        struct Speech
        {
            public float Began;
            public float Last;
        }

        readonly Dictionary<ulong, DMVoiceMouth> mouths = new Dictionary<ulong, DMVoiceMouth>();
        readonly Dictionary<ulong, Speech> speeches = new Dictionary<ulong, Speech>();
        readonly DMVoiceSettings settings;
        readonly int sampleRate;
        readonly Transform parent;

        public DMMonsterMouths(DMVoiceSettings settings, int sampleRate, Transform parent)
        {
            this.settings = settings;
            this.sampleRate = sampleRate;
            this.parent = parent;
        }

        /// <param name="monster">Its network object.</param>
        /// <param name="speaker">Whose voice it is: how loud this player hears them counts here too, and muted is muted.</param>
        public void Hear(ulong monster, ulong speaker, ushort number, float[] samples, int count)
        {
            if (mouths.TryGetValue(monster, out DMVoiceMouth mouth) && mouth.ClientId != speaker)
            {
                Object.Destroy(mouth.gameObject);
                mouth = null;
            }
            if (mouth == null)
            {
                mouth = DMVoiceMouth.Create(speaker, settings, sampleRate, parent, settings.cottonOpening);
                mouths[monster] = mouth;
            }
            float now = Time.unscaledTime;
            if (!speeches.TryGetValue(monster, out Speech speech) || now - speech.Last > AnewAfter)
            {
                speech.Began = now;
            }
            speech.Last = now;
            speeches[monster] = speech;
            mouth.Hear(number, samples, count);
        }

        public bool IsSpeaking(ulong monster) => mouths.TryGetValue(monster, out DMVoiceMouth mouth) && mouth.IsSpeaking;

        public void Follow()
        {
            foreach (KeyValuePair<ulong, DMVoiceMouth> one in mouths)
            {
                DMMonster monster = Find(one.Key);
                DMSettings options = DMSettings.Current;
                bool cotton = speeches.TryGetValue(one.Key, out Speech speech) && speech.Last - speech.Began >= settings.cottonAfter;
                one.Value.Open(cotton ? settings.cottonCutoff : settings.cottonOpening);
                float volume = monster == null ? 0f : options.voiceVolume * options.VolumeOf(DMVoiceChat.PersonOf(one.Value.ClientId)) * settings.cottonVolume;
                one.Value.Follow(monster != null ? monster.transform.position + Vector3.up * monster.Height * 0.9f : one.Value.transform.position, volume);
            }
        }

        static DMMonster Find(ulong id)
        {
            foreach (DMMonster monster in DMMonster.All)
            {
                if (monster.NetworkObjectId == id)
                {
                    return monster;
                }
            }
            return null;
        }

        public void Clear()
        {
            foreach (DMVoiceMouth mouth in mouths.Values)
            {
                if (mouth != null)
                {
                    Object.Destroy(mouth.gameObject);
                }
            }
            mouths.Clear();
            speeches.Clear();
        }
    }
}
