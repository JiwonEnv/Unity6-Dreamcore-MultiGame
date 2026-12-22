using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>
    /// Host: what the room remembers about people (by Steam account, or nickname in rooms without Steam): the character
    /// and clothes of those who dropped out, who left the dream that is running, and who was sent away. Gone with the room.
    /// </summary>
    public class DMRoomMemory
    {
        readonly Dictionary<string, DMPlayerEntry> left = new Dictionary<string, DMPlayerEntry>();
        readonly HashSet<string> leftThisRound = new HashSet<string>();
        readonly HashSet<string> kicked = new HashSet<string>();

        public static string KeyFor(ulong steamId, string nickname) => steamId != 0 ? steamId.ToString() : "name:" + nickname;

        public void Clear()
        {
            left.Clear();
            leftThisRound.Clear();
            kicked.Clear();
        }

        /// <summary>Someone went away. Only a chosen character is kept for them.</summary>
        public void Remember(string person, DMPlayerEntry entry, bool duringRound)
        {
            if (entry.Ready)
            {
                left[person] = entry;
            }
            if (duringRound)
            {
                leftThisRound.Add(person);
            }
        }

        /// <summary>They are back: what they had, once.</summary>
        public bool TryRecall(string person, out DMPlayerEntry entry) => left.Remove(person, out entry);

        /// <summary>A new dream, or back in the waiting room: whoever dropped out may come in again.</summary>
        public void RoundEnded() => leftThisRound.Clear();

        /// <summary>Dropped out of the running dream: back in with the next one, even if the room takes people meanwhile.</summary>
        public bool MustWait(string person) => leftThisRound.Contains(person);

        public void Kick(string person)
        {
            kicked.Add(person);
            left.Remove(person);
        }

        public bool IsKicked(string person) => kicked.Contains(person);
    }
}
