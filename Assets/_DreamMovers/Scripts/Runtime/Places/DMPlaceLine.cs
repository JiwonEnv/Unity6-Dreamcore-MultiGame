using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The name of the room the player has just walked into, for a moment. Through a corridor and back into the same room
    /// says nothing again. What is special about the room stands below it. How long: <see cref="DMRoomNames.seconds"/>.
    /// </summary>
    public class DMPlaceLine
    {
        const float LookEvery = 0.2f;

        readonly Label label;
        readonly Label note;
        bool hasNote;
        string told;
        float until;
        float nextLook;

        public DMPlaceLine(Label label, Label note)
        {
            this.label = label;
            this.note = note;
            label.style.display = DisplayStyle.None;
            note.style.display = DisplayStyle.None;
        }

        /// <param name="eye">Whose eyes the player looks through.</param>
        public void Update(Vector3 eye)
        {
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + LookEvery;
                string name = DMPlaces.NameAt(eye);
                if (name != null && name != told)
                {
                    told = name;
                    label.text = name;
                    string about = DMPlaces.NoteAt(eye);
                    hasNote = about != null;
                    note.text = about ?? note.text;
                    until = Time.time + DMGameState.Instance.Settings.roomNames.seconds;
                }
            }
            DMMotion.Show(label, Time.time < until);
            DMMotion.Show(note, hasNote && Time.time < until);
        }
    }
}
