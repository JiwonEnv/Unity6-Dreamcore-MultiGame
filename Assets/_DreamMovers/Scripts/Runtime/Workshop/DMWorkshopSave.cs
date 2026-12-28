using System;
using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>
    /// The run's progress, kept on the host's PC in one file
    /// (<see cref="DMWorkshopSaveFile"/>).
    /// </summary>
    [Serializable]
    public class DMWorkshopSave : DMSave
    {
        /// <summary>False: nobody has been in the workshop since the last full game over.</summary>
        public bool started;
        public int money;
        public int reputation;
        public int roundsPlayed;
        public int paymentsMade;
        /// <summary>What has to be paid before the next dream (a payment day).</summary>
        public int bill;
        public bool paymentDay;
        /// <summary>The merchant comes by on this visit to the workshop.</summary>
        public bool merchantDay;
        /// <summary>How long this visit to the workshop has lasted: he comes and goes by it.</summary>
        public float workshopSeconds;
        /// <summary>The chosen <see cref="DMDreamStrength"/>'s asset name; empty: the usual one.</summary>
        public string strength = "";
        public int nextItemId = 1;
        public List<DMStoredItem> items = new List<DMStoredItem>();
        public List<DMSavedFacility> facilities = new List<DMSavedFacility>();
        public List<DMSavedEquipment> equipment = new List<DMSavedEquipment>();
        public List<DMSavedOffer> offers = new List<DMSavedOffer>();
        /// <summary>The quilt on the wall (<see cref="DMPatchworkWall"/>), the oldest first.</summary>
        public List<DMSavedPatch> patches = new List<DMSavedPatch>();
    }
}
