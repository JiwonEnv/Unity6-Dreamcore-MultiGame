namespace DreamMovers
{
    /// <summary>
    /// Dev and test hooks: -dmhost hosts at once, -dmclient=IP joins at once. With -dmsteam both go over Steam
    /// instead, and -dmclient takes the host's Steam ID (the host prints it as "hosting over Steam as ...").
    /// Players never see this: they host and join from the menu.
    /// </summary>
    public static class DMRoomFromCommandLine
    {
        /// <summary>Was a room asked for? Then <see cref="DMSession.EnterAskedRoom"/> goes there.</summary>
        public static bool Ask()
        {
            bool steam = DMArgs.Has("dmsteam");
            DMConnection connection = steam ? DMConnection.Steam : DMConnection.Address;
            if (DMArgs.Has("dmhost"))
            {
                DMSession.Ask(DMSessionRole.Host, connection, DMSession.Address, DMSession.SteamHost);
                return true;
            }
            bool toSomeone = DMArgs.TryGet("dmclient=", out string host);
            if (!toSomeone && !DMArgs.Has("dmclient"))
            {
                return false;
            }
            ulong steamHost = DMSession.SteamHost;
            if (toSomeone && steam && !ulong.TryParse(host, out steamHost))
            {
                DMSession.ShowMenuMessage(DMConnectionMessages.NeedsHostSteamId);
                return false;
            }
            DMSession.Ask(DMSessionRole.Client, connection, toSomeone ? host : DMSession.Address, steamHost);
            return true;
        }
    }
}
