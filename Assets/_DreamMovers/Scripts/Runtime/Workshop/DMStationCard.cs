namespace DreamMovers
{
    /// <summary>One card on a station's screen: a quest, a repair, a bill.</summary>
    public struct DMStationCard
    {
        public string Title;
        public string Detail;
        /// <summary>One line each; a line starting with "!" is something still missing (shown in the warning color).</summary>
        public string[] Notes;
        /// <summary>Null: no button.</summary>
        public string Button;
        public bool Enabled;
    }
}
