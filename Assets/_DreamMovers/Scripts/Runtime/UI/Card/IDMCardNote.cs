namespace DreamMovers
{
    /// <summary>A part of a thing that has a line to say on its card (<see cref="DMItemCard"/>).</summary>
    public interface IDMCardNote
    {
        /// <summary>The line, or null.</summary>
        string CardNote { get; }
        /// <summary>To be done now: it stands out.</summary>
        bool IsCardNoteUrgent { get; }
        /// <summary>Another number whenever the line is another one; the card asks for the line only then.</summary>
        int CardNoteState { get; }
    }
}
