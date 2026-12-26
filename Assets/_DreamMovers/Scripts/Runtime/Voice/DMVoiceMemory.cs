using System.Collections.Generic;
using System.Linq;

namespace DreamMovers
{
    /// <summary>
    /// The last few things each player said, cut into short clips at the pauses. Memory only: nothing here is ever written
    /// to a file or sent anywhere but back to the same room.
    /// </summary>
    public class DMVoiceMemory
    {
        readonly DMVoiceMemorySettings settings;
        readonly Dictionary<ulong, List<DMVoiceClip>> kept = new Dictionary<ulong, List<DMVoiceClip>>();
        /// <summary>What each player is saying right now.</summary>
        readonly Dictionary<ulong, DMVoiceClip> open = new Dictionary<ulong, DMVoiceClip>();
        readonly List<ulong> ended = new List<ulong>();

        public DMVoiceMemory(DMVoiceMemorySettings settings) => this.settings = settings;

        public int CountOf(ulong speaker) => kept.TryGetValue(speaker, out List<DMVoiceClip> clips) ? clips.Count : 0;

        public bool IsEmpty => kept.Count == 0 && open.Count == 0;

        public void Add(ulong speaker, byte[] packed, int length, byte micVolume, float now, float seconds, float level, DMVoiceMoment moment = DMVoiceMoment.None)
        {
            if (open.TryGetValue(speaker, out DMVoiceClip clip) && (now - clip.EndedAt > settings.pauseSeconds || now - clip.StartedAt + seconds > settings.longest))
            {
                Close(speaker, clip);
                clip = null;
            }
            if (clip == null)
            {
                clip = new DMVoiceClip(speaker, now, moment);
                open[speaker] = clip;
            }
            clip.Add(packed, length, micVolume, now, seconds, level);
        }

        /// <summary>Ends what was said once the player has been quiet for long enough.</summary>
        public void Tick(float now)
        {
            ended.Clear();
            foreach (KeyValuePair<ulong, DMVoiceClip> one in open)
            {
                if (now - one.Value.EndedAt > settings.pauseSeconds)
                {
                    ended.Add(one.Key);
                }
            }
            foreach (ulong speaker in ended)
            {
                Close(speaker, open[speaker]);
            }
        }

        void Close(ulong speaker, DMVoiceClip clip)
        {
            open.Remove(speaker);
            if (clip.Seconds < settings.shortest || clip.Level < settings.quietest)
            {
                return;
            }
            if (!kept.TryGetValue(speaker, out List<DMVoiceClip> clips))
            {
                kept.Add(speaker, clips = new List<DMVoiceClip>());
            }
            while (clips.Count >= settings.eachPerson)
            {
                clips.RemoveAt(0);
            }
            clips.Add(clip);
        }

        /// <summary>Adds everyone something is kept of.</summary>
        public void GetSpeakers(List<ulong> into)
        {
            foreach (KeyValuePair<ulong, List<DMVoiceClip>> one in kept)
            {
                if (one.Value.Count > 0)
                {
                    into.Add(one.Key);
                }
            }
        }

        /// <summary>Takes one of the player's clips out: nothing is said twice. Null when there is none.</summary>
        /// <param name="pick">0..1: which.</param>
        public DMVoiceClip Take(ulong speaker, float pick)
        {
            if (CountOf(speaker) == 0)
            {
                return null;
            }
            List<DMVoiceClip> clips = kept[speaker];
            int index = System.Math.Min((int)(pick * clips.Count), clips.Count - 1);
            DMVoiceClip clip = clips[index];
            clips.RemoveAt(index);
            return clip;
        }

        /// <summary>As <see cref="Take(ulong, float)"/>, but only among those said at a time most like this one.</summary>
        public DMVoiceClip TakeFitting(ulong speaker, DMVoiceMoment moment, float pick)
        {
            if (CountOf(speaker) == 0)
            {
                return null;
            }
            List<DMVoiceClip> clips = kept[speaker];
            int most = clips.Max(c => DMVoiceMoments.Alike(c.Moment, moment));
            List<DMVoiceClip> best = clips.Where(c => DMVoiceMoments.Alike(c.Moment, moment) == most).ToList();
            DMVoiceClip clip = best[System.Math.Min((int)(pick * best.Count), best.Count - 1)];
            clips.Remove(clip);
            return clip;
        }

        public void Forget(ulong speaker)
        {
            kept.Remove(speaker);
            open.Remove(speaker);
        }

        public void Clear()
        {
            kept.Clear();
            open.Clear();
        }
    }
}
