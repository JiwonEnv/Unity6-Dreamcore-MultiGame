namespace DreamMovers
{
    /// <summary>A line on a card with a value at its right end: "얼룩 지우기 … 65%". For what is read at a glance; whole sentences go into <see cref="DMStationCard.Notes"/>.</summary>
    public readonly struct DMStationLine
    {
        public readonly string Text;
        /// <summary>Empty: only the text.</summary>
        public readonly string Value;
        /// <summary>Something on top of what has to be done (smaller, under the others).</summary>
        public readonly bool IsExtra;

        public DMStationLine(string text, string value, bool isExtra = false)
        {
            Text = text;
            Value = value;
            IsExtra = isExtra;
        }
    }
}
