using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Speaks with the voice of one player: something they really said earlier in this dream. It keeps to the one person it
    /// first picked. The host sends the kept words to everyone as they were said, so all hear the same. It can be told from
    /// the real one: it sounds as if through cotton, no mark of talking shows by that player's name, and now and
    /// then it does not fit what is going on (<see cref="DMMimicSettings.fitting"/>). It is meant to be believed for a second
    /// or two: it likes to answer, speaks from out of sight and only as someone who is not there, then stands and waits. Nobody who said no is ever heard (<see cref="DMVoiceKeeper"/>).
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
        /// <summary>It says this to them.</summary>
        DMDoll listener;
        bool answers;
        /// <summary>The listener was talking when it was last looked: their stopping is one chance to answer.</summary>
        bool wasTalking;
        float lurksUntil;
        Vector3? calledFrom;

        DMMimicSettings Own => (DMMimicSettings)Settings;

        /// <summary>Server: whose voice it speaks with, once it has picked.</summary>
        public ulong? Person => person;
        public int Times => times;

        /// <summary>Server: standing where it spoke, for whoever comes to look.</summary>
        public bool IsLurking => Monster.State == DMMonsterState.Patrol && Own.lurkSeconds > 0f && Time.time < lurksUntil;

        /// <summary>
        /// Server: where it looks while it does, or null. Where the listener was when it spoke, and only if a wall was in
        /// between: it must not find someone by their words who was safe behind its back.
        /// </summary>
        public Vector3? LurksToward => IsLurking ? calledFrom : null;

        public override bool Plants => base.Plants || IsLurking;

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
            if (keeper == null || !keeper.IsOn || DMVoiceChat.Instance == null)
            {
                return;
            }
            listener = Listener();
            if (listener == null || !PickPerson(keeper.Memory) || !IsBelievable(keeper.Memory))
            {
                wasTalking = false;
                return;
            }
            answers = StopsTalking(keeper) && Random.value < Own.answerChance;
            if (answers || Time.time >= notBefore + Own.waitForWords)
            {
                wasTalking = false;
                Begin(true);
            }
        }

        /// <summary>True once, when the listener has just finished saying something.</summary>
        bool StopsTalking(DMVoiceKeeper keeper)
        {
            float quiet = keeper.Memory.SecondsQuiet(listener.OwnerClientId, Time.time);
            if (quiet < keeper.Settings.pauseSeconds)
            {
                wasTalking = true;
                return false;
            }
            bool stops = wasTalking && quiet <= keeper.Settings.answerWithin;
            wasTalking = false;
            return stops;
        }

        /// <summary>The one it speaks as could be over there, and nobody sees who it really is.</summary>
        bool IsBelievable(DMVoiceMemory memory)
        {
            DMDoll real = DMDoll.ForClient(person.Value);
            if (real == null || memory.SecondsQuiet(person.Value, Time.time) < Own.afterTheRealOne)
            {
                return false;
            }
            // Alone in the house there is only the own voice to hear.
            if (real == listener ? DMDoll.All.Count > 1 : (real.transform.position - listener.transform.position).sqrMagnitude < Own.apart * Own.apart)
            {
                return false;
            }
            return !Own.onlyUnseen || !IsSeenBy(listener);
        }

        Vector3 Head => transform.position + Vector3.up * (Monster.Height * 0.9f);

        bool IsSeenBy(DMDoll doll)
        {
            const float HalfView = 60f;
            return Vector3.Angle(doll.ViewRotation * Vector3.forward, Head - doll.EyePosition) < HalfView
                && !DMPhysics.StaticLinecast(doll.EyePosition, Head, doll.transform, transform);
        }

        void Rest(float atLeast) => notBefore = Time.time + atLeast + Random.value * Own.cooldownSpread;

        /// <summary>The closest doll, when it is neither too near to be fooled nor too far to hear.</summary>
        DMDoll Listener()
        {
            DMDoll nearest = null;
            float closest = float.MaxValue;
            foreach (DMDoll doll in DMDoll.All)
            {
                float distance = (doll.transform.position - transform.position).sqrMagnitude;
                if (distance < closest)
                {
                    closest = distance;
                    nearest = doll;
                }
            }
            return closest >= Own.nearest * Own.nearest && closest <= Own.farthest * Own.farthest ? nearest : null;
        }

        DMVoiceClip PickWords()
        {
            DMVoiceKeeper keeper = DMVoiceKeeper.Instance;
            if (!person.HasValue || keeper == null)
            {
                return null;
            }
            if (listener == null || Random.value >= Own.fitting)
            {
                return keeper.Memory.Take(person.Value, Random.value);
            }
            DMVoiceMoment moment = DMVoiceMoments.Of(listener, keeper.Settings.closeMeters);
            return keeper.Memory.TakeFitting(person.Value, answers ? moment | DMVoiceMoment.Answering : moment, Random.value);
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
            lurksUntil = clip != null ? Time.time + clip.Seconds + Own.lurkSeconds : 0f;
            calledFrom = listener != null && DMPhysics.StaticLinecast(listener.EyePosition, Head, listener.transform, transform)
                ? listener.EyePosition : (Vector3?)null;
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
