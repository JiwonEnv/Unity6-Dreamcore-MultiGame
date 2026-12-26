using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Which sound each moment makes. The one in Resources (Assets/_DreamMovers/Resources/DMSoundList.asset) is the
    /// game's: it is needed in every scene, menus included, and nothing has to reference it.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Sound List (소리 목록)", fileName = "DMSoundList")]
    public class DMSoundList : ScriptableObject
    {
        public const string ResourceName = "DMSoundList";

        [Serializable]
        public struct Entry
        {
            [Tooltip("언제")]
            public DMSoundCue cue;
            [Tooltip("무슨 소리. 비워 두면 조용하다.")]
            public DMSound sound;
        }

        [SerializeField] List<Entry> entries = new List<Entry>();

        [Tooltip("몬스터가 가까이서 쫓을 때 나오는 음악")]
        [SerializeField] DMTension.Settings tension = new DMTension.Settings();

        [Tooltip("벽 너머에서 나는 소리")]
        [SerializeField] DMWallSound behindWalls = new DMWallSound();

        public DMTension.Settings Tension => tension;
        public DMWallSound BehindWalls => behindWalls;

        Dictionary<DMSoundCue, DMSound> byCue;

        public IReadOnlyList<Entry> Entries => entries;

        public DMSound Find(DMSoundCue cue)
        {
            if (byCue == null)
            {
                byCue = new Dictionary<DMSoundCue, DMSound>();
                foreach (Entry entry in entries)
                {
                    byCue[entry.cue] = entry.sound;
                }
            }
            return byCue.TryGetValue(cue, out DMSound sound) ? sound : null;
        }

        /// <summary>Editor tools and tests: adds the entry, or swaps the sound of the one there.</summary>
        public void Set(DMSoundCue cue, DMSound sound)
        {
            int index = entries.FindIndex(e => e.cue == cue);
            var entry = new Entry { cue = cue, sound = sound };
            if (index >= 0)
            {
                entries[index] = entry;
            }
            else
            {
                entries.Add(entry);
            }
            byCue = null;
        }

        void OnValidate() => byCue = null;
    }
}
