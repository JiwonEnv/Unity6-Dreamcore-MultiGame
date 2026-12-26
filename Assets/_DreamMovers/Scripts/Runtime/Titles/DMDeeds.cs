using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Server: how much each player did of everything in this dream. Whatever happens in one moment is added where it happens
    /// (<see cref="Add"/>), what goes on all the time by <see cref="DMDeedWatch"/>. <see cref="DMTitles"/> empties it for each dream.
    /// </summary>
    public static class DMDeeds
    {
        static readonly Dictionary<(ulong, DMDeed), float> Done = new Dictionary<(ulong, DMDeed), float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => Done.Clear();

        /// <summary>Only counts on the server and while the round is on.</summary>
        public static void Add(ulong clientId, DMDeed deed, float amount = 1f)
        {
            if (DMNet.IsServer && DMMonster.RoundIsOn)
            {
                Done[(clientId, deed)] = Exactly(clientId, deed) + amount;
            }
        }

        static float Exactly(ulong clientId, DMDeed deed) => Done.TryGetValue((clientId, deed), out float amount) ? amount : 0f;

        /// <summary>In whole pieces, metres or seconds, as it is shown.</summary>
        public static int Of(ulong clientId, DMDeed deed) => Mathf.FloorToInt(Exactly(clientId, deed) + 0.001f);
    }
}
