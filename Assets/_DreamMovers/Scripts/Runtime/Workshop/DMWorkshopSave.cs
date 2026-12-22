using System;
using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>
    /// The run's progress, kept on the host's PC in one file. Raise <see cref="CurrentVersion"/> when a field changes its
    /// meaning and convert old files in <see cref="DMWorkshopSaveFile"/>; new fields just get their default.
    /// </summary>
    [Serializable]
    public class DMWorkshopSave
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        /// <summary>False: nobody has been in the workshop since the last full game over.</summary>
        public bool started;
        public int money;
        public int reputation;
        public int roundsPlayed;
        public int paymentsMade;
        /// <summary>What has to be paid before the next dream (a payment day, or a repair fee the money did not cover).</summary>
        public int bill;
        public bool paymentDay;
        public bool merchantHere;
        public int nextItemId = 1;
        public List<DMStoredItem> items = new List<DMStoredItem>();
        public List<DMSavedFacility> facilities = new List<DMSavedFacility>();
        public List<DMSavedOffer> offers = new List<DMSavedOffer>();
    }
}
