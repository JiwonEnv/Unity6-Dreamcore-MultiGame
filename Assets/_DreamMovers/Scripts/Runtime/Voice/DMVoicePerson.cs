using System;

namespace DreamMovers
{
    /// <summary>The own volume a player set for one other player (saved with the settings).</summary>
    [Serializable]
    public class DMVoicePerson
    {
        /// <summary>Steam account number, or the nickname in rooms without Steam.</summary>
        public string id = string.Empty;
        /// <summary>0..2, 1 = as sent.</summary>
        public float volume = 1f;
        public bool muted;
    }
}
