namespace DreamMovers
{
    /// <summary>How a room connects its players.</summary>
    public enum DMConnection
    {
        /// <summary>IP address and port 7777 (Unity Transport). Development, tests and the two-process check.</summary>
        Address,
        /// <summary>Steam relay to the host's Steam ID. No address is shown and no port has to be opened.</summary>
        Steam
    }
}
