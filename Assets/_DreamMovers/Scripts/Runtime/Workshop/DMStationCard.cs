namespace DreamMovers
{
    /// <summary>One card on a station's screen: a quest, a repair, a bill.</summary>
    public struct DMStationCard
    {
        public string Title;
        /// <summary>Null: no picture.</summary>
        public UnityEngine.Texture2D Icon;
        /// <summary>Small at the top right: how many there are of how many; null: nothing.</summary>
        public string Corner;
        /// <summary>The one that was picked out of all: its frame says so.</summary>
        public bool IsChosen;
        /// <summary>Not to be had yet: the whole card is dimmer.</summary>
        public bool IsLocked;
        /// <summary>A bigger picture under the title; null: none.</summary>
        public UnityEngine.RenderTexture Photo;
        /// <summary>The photo only shows as a shadow: not found yet.</summary>
        public bool IsShadow;
        public string Detail;
        /// <summary>What to do and what it asks, one under the other; null: none.</summary>
        public DMStationLine[] Lines;
        /// <summary>The big number over the button (what it pays); null: none.</summary>
        public string Pay;
        /// <summary>Small, beside <see cref="Pay"/>.</summary>
        public string PaySide;
        /// <summary>One line each; a line starting with "!" is something still missing (shown in the warning color).</summary>
        public string[] Notes;
        /// <summary>Null: no button.</summary>
        public string Button;
        public bool Enabled;
        /// <summary>The button throws something away for good: it does not stand out like the others.</summary>
        public bool IsRisky;
        /// <summary>The money for the button is missing: it says so in the warning color.</summary>
        public bool IsShort;
        /// <summary>Null: no second button.</summary>
        public string Second;
        public bool SecondEnabled;
    }
}
