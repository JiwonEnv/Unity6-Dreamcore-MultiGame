using System.Text;

namespace DreamMovers
{
    /// <summary>What a player sends when knocking on a room, and how it is packed into bytes.</summary>
    public struct DMJoinRequest
    {
        public string Version;
        public string Nickname;
        /// <summary>The account the player says they are; the host checks it against the Steam connection.</summary>
        public ulong SteamId;
        /// <summary>The clothes picked last time.</summary>
        public DMLook Look;

        public static byte[] Payload(string version, string nickname, ulong steamId = 0, DMLook look = default) =>
            Encoding.UTF8.GetBytes($"{version}\n{DMSettings.CleanNickname(nickname)}\n{steamId}\n{look.costume}\n{look.color}\n{look.hat}\n{look.extras.packed}");

        public static DMJoinRequest Read(byte[] payload)
        {
            if (payload == null || payload.Length == 0 || payload.Length > 256)
            {
                return default;
            }
            string[] parts = Encoding.UTF8.GetString(payload).Split('\n');
            return new DMJoinRequest
            {
                Version = parts.Length > 0 ? parts[0] : null,
                Nickname = parts.Length > 1 ? DMSettings.CleanNickname(parts[1]) : string.Empty,
                SteamId = parts.Length > 2 && ulong.TryParse(parts[2], out ulong steamId) ? steamId : 0,
                Look = new DMLook(Number(parts, 3), Number(parts, 4), Number(parts, 5),
                    new DMWornCosmetics { packed = parts.Length > 6 && ulong.TryParse(parts[6], out ulong extras) ? extras : 0 })
            };
        }

        static byte Number(string[] parts, int index) => parts.Length > index && byte.TryParse(parts[index], out byte number) ? number : (byte)0;
    }
}
