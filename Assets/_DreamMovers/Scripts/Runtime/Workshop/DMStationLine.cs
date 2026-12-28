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

        /// <summary>A task of this kind: its picture stands in front.</summary>
        public readonly DMObjectiveKind? Kind;

        public DMStationLine(DMObjectiveKind kind, string text, string value) : this(text, value) => Kind = kind;

        public DMStationLine(string text, string value, bool isExtra = false)
        {
            Text = text;
            Value = value;
            IsExtra = isExtra;
            Kind = null;
        }
    }
}
