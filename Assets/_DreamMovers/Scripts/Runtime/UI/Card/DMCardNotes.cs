using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>What the parts of a thing have to say on its card: one line, the urgent one first.</summary>
    public class DMCardNotes
    {
        readonly List<IDMCardNote> parts = new List<IDMCardNote>();

        /// <summary>Another number whenever a part has another line.</summary>
        public int State { get; private set; }

        public void Look(DMValuable item)
        {
            item.GetComponents(parts);
            State = 0;
            foreach (IDMCardNote part in parts)
            {
                State = State * 397 + part.CardNoteState;
            }
        }

        /// <summary>The line, or null.</summary>
        public string Line(out bool urgent)
        {
            IDMCardNote told = parts.Find(part => part.IsCardNoteUrgent && part.CardNote != null) ?? parts.Find(part => part.CardNote != null);
            urgent = told != null && told.IsCardNoteUrgent;
            return told?.CardNote;
        }
    }
}
