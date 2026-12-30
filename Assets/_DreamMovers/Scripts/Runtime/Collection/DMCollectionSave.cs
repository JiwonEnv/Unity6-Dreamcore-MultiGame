using System;
using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>One player's collection as it lies in the file. Cosmetics by their asset's name.</summary>
    [Serializable]
    public class DMCollectionSave : DMSave
    {
        public List<string> owned = new List<string>();
        /// <summary>Owned, but not looked at in the collection yet.</summary>
        public List<string> fresh = new List<string>();
        public List<DMTallyCount> tallies = new List<DMTallyCount>();

        /// <summary>The antiques brought home (<see cref="DMAntiqueBook"/>).</summary>
        public List<DMAntiqueRecord> antiques = new List<DMAntiqueRecord>();

        /// <summary>Most antiques that were brought home from one won dream.</summary>
        public int mostAntiques;
        /// <summary>Dreams won one after another: now, and the most there ever were.</summary>
        public int streak;
        public int longestStreak;
        /// <summary>Furthest throw into the workshop's basket (m).</summary>
        public float furthestToss;

        public int CountOf(DMTally tally) => tallies.Find(entry => entry.tally == tally)?.count ?? 0;

        public void Count(DMTally tally, int by)
        {
            DMTallyCount entry = tallies.Find(e => e.tally == tally);
            if (entry == null)
            {
                entry = new DMTallyCount { tally = tally };
                tallies.Add(entry);
            }
            entry.count += by;
        }
    }
}
