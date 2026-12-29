using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>
    /// Host: what the room remembers about people (by Steam account, or nickname in rooms without Steam): who was
    /// sent away. Gone with the room. Clothes come along with each join request.
    /// </summary>
    public class DMRoomMemory
    {
        readonly HashSet<string> kicked = new HashSet<string>();

        public static string KeyFor(ulong steamId, string nickname) => steamId != 0 ? steamId.ToString() : "name:" + nickname;

        public void Clear() => kicked.Clear();

        public void Kick(string person) => kicked.Add(person);

        public bool IsKicked(string person) => kicked.Contains(person);
    }
}
