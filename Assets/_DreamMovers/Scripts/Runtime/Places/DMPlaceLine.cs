using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The name of the room the player has just walked into, for a moment. Through a corridor and back into the same room
    /// says nothing again. How long: <see cref="DMRoomNames.seconds"/>.
    /// </summary>
    public class DMPlaceLine
    {
        const float LookEvery = 0.2f;

        readonly Label label;
        string told;
        float until;
        float nextLook;

        public DMPlaceLine(Label label)
        {
            this.label = label;
            label.style.display = DisplayStyle.None;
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
                    until = Time.time + DMGameState.Instance.Settings.roomNames.seconds;
                }
            }
            DMMotion.Show(label, Time.time < until);
        }
    }
}
