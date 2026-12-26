using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>Host: who is in the room, by what they sent when they knocked: name, clothes and Steam account.</summary>
    public static class DMRoomPlayers
    {
        static readonly Dictionary<ulong, string> Names = new Dictionary<ulong, string>();
        static readonly Dictionary<ulong, DMLook> Looks = new Dictionary<ulong, DMLook>();
        /// <summary>The Steam account behind each player (rooms over Steam only).</summary>
        static readonly Dictionary<ulong, ulong> Accounts = new Dictionary<ulong, ulong>();
        /// <summary>Let in but not connected yet, and since when (Netcode adds them a frame later): they count toward the room size.</summary>
        public static readonly Dictionary<ulong, float> Arriving = new Dictionary<ulong, float>();

        public static void Add(ulong clientId, DMJoinRequest join)
        {
            Accounts[clientId] = join.SteamId;
            Names[clientId] = string.IsNullOrEmpty(join.Nickname) ? DefaultName(clientId) : join.Nickname;
            Looks[clientId] = join.Look;
        }

        public static void Remove(ulong clientId)
        {
            Names.Remove(clientId);
            Looks.Remove(clientId);
            Accounts.Remove(clientId);
            Arriving.Remove(clientId);
        }

        public static void Clear()
        {
            Names.Clear();
            Looks.Clear();
            Accounts.Clear();
            Arriving.Clear();
        }

        public static bool IsKnown(ulong clientId) => Names.ContainsKey(clientId);

        public static bool HasAccount(ulong steamId) => Accounts.ContainsValue(steamId);

        /// <summary>Server: the Steam account of a player, 0 in rooms without Steam.</summary>
        public static ulong SteamIdFor(ulong clientId) => Accounts.TryGetValue(clientId, out ulong id) ? id : 0;

        /// <summary>Server: what a player came in wearing. The first of everything for one this game does not have.</summary>
        public static DMLook LookFor(ulong clientId) => Looks.TryGetValue(clientId, out DMLook look) && DMWardrobeData.Current.Has(look) ? look : default;

        /// <summary>Server: a player changed their name in the room.</summary>
        public static void SetName(ulong clientId, string name) => Names[clientId] = name;

        /// <summary>Server: the nickname a player sent when joining, or changed to since.</summary>
        public static string NameFor(ulong clientId) => Names.TryGetValue(clientId, out string name) ? name : DefaultName(clientId);

        static string DefaultName(ulong clientId) => DMText.With($"플레이어 {clientId + 1}");
    }
}
