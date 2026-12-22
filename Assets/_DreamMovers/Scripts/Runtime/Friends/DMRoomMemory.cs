using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>
    /// Host: what the room remembers about people (by Steam account, or nickname in rooms without Steam): who left the
    /// dream that is running, and who was sent away. Gone with the room. Clothes come along with each join request.
    /// </summary>
    public class DMRoomMemory
    {
        readonly HashSet<string> leftThisRound = new HashSet<string>();
        readonly HashSet<string> kicked = new HashSet<string>();

        public static string KeyFor(ulong steamId, string nickname) => steamId != 0 ? steamId.ToString() : "name:" + nickname;

        public void Clear()
        {
            leftThisRound.Clear();
            kicked.Clear();
        }

        public void LeftDuringRound(string person) => leftThisRound.Add(person);

        /// <summary>A new dream, or back in the waiting room: whoever dropped out may come in again.</summary>
        public void RoundEnded() => leftThisRound.Clear();

        /// <summary>Dropped out of the running dream: back in with the next one, even if the room takes people meanwhile.</summary>
        public bool MustWait(string person) => leftThisRound.Contains(person);

        public void Kick(string person) => kicked.Add(person);

        public bool IsKicked(string person) => kicked.Contains(person);
    }
}
