using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Speaks with the voice of one player: something they really said earlier in this dream. It keeps to the one person it
    /// first picked. The host sends the kept words to everyone as they were said, so all hear the same. It can be told from
    /// the real one: it sounds as if through cotton, no mark of talking shows by that player's name, and now and
    /// then it does not fit what is going on (<see cref="DMMimicSettings.fitting"/>). Nobody who said no is ever heard (<see cref="DMVoiceKeeper"/>).
    /// </summary>
    public class DMMimicAbility : DMMonsterAbility
    {
        readonly List<ulong> speakers = new List<ulong>();
        ulong? person;
        DMVoiceClip clip;
        int nextPiece;
        ushort number;
        int times;
        float notBefore = float.NaN;

        DMMimicSettings Own => (DMMimicSettings)Settings;

        /// <summary>Server: whose voice it speaks with, once it has picked.</summary>
        public ulong? Person => person;
        public int Times => times;

        /// <summary>Server, while the monster is calm: says something if it is time, and someone would hear it.</summary>
        public void TrySpeak()
        {
            if (float.IsNaN(notBefore))
            {
                Rest(Own.cooldownSeconds);
            }
            if (Time.time < notBefore || IsBusy || times >= Own.timesPerDream)
            {
                return;
            }
            DMVoiceKeeper keeper = DMVoiceKeeper.Instance;
            if (keeper == null || !keeper.IsOn || DMVoiceChat.Instance == null || Listener() == null || !PickPerson(keeper.Memory))
            {
                return;
            }
            Begin(true);
        }

        void Rest(float atLeast) => notBefore = Time.time + atLeast + Random.value * Own.cooldownSpread;

        /// <summary>The closest doll, when it is neither too near to be fooled nor too far to hear.</summary>
        DMDoll Listener()
        {
            DMDoll listener = null;
            float closest = float.MaxValue;
            foreach (DMDoll doll in DMDoll.All)
            {
                float distance = (doll.transform.position - transform.position).sqrMagnitude;
                if (distance < closest)
                {
                    closest = distance;
                    listener = doll;
                }
            }
            return closest >= Own.nearest * Own.nearest && closest <= Own.farthest * Own.farthest ? listener : null;
        }

        DMVoiceClip PickWords()
        {
            DMVoiceKeeper keeper = DMVoiceKeeper.Instance;
            if (!person.HasValue || keeper == null)
            {
                return null;
            }
            DMDoll listener = Listener();
            return listener != null && Random.value < Own.fitting
                ? keeper.Memory.TakeFitting(person.Value, DMVoiceMoments.Of(listener, keeper.Settings.closeMeters), Random.value)
                : keeper.Memory.Take(person.Value, Random.value);
        }

        bool PickPerson(DMVoiceMemory memory)
        {
            if (!person.HasValue)
            {
                speakers.Clear();
                memory.GetSpeakers(speakers);
                if (speakers.Count == 0)
                {
                    return false;
                }
                person = speakers[Random.Range(0, speakers.Count)];
            }
            return memory.CountOf(person.Value) > 0;
        }

        protected override void Execute()
        {
            clip = PickWords();
            nextPiece = 0;
            times++;
            Rest(Own.cooldownSeconds);
        }

        protected override bool IsDone()
        {
            // Taken back in the middle of it: not another word.
            if (clip == null || DMVoiceChat.Instance == null || !DMVoiceKeeper.Instance.Keeps(clip.Speaker))
            {
                return true;
            }
            while (nextPiece < clip.Pieces.Count && PhaseAge >= clip.Pieces[nextPiece].At)
            {
                DMVoiceChat.Instance.SpeakAs(Monster, clip.Speaker, ++number, clip.Pieces[nextPiece]);
                nextPiece++;
            }
            return nextPiece >= clip.Pieces.Count;
        }

        protected override void Ended() => clip = null;
    }
}
