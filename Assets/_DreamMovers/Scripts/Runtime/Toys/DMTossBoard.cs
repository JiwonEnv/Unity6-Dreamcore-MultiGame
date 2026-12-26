using System;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Who threw a toy into the basket from the furthest since the room opened, on the room's state object, so that it is
    /// still there after a dream. Everyone hears of every hit. Without this part the basket is only a basket.
    /// </summary>
    [RequireComponent(typeof(DMGameState))]
    public class DMTossBoard : NetworkBehaviour
    {
        public static DMTossBoard Instance { get; private set; }

        readonly NetworkVariable<DMToss> best = new NetworkVariable<DMToss>();

        /// <summary>Nobody yet while its meters are 0.</summary>
        public DMToss Best => best.Value;
        /// <summary>Everywhere: one went in, and whether from further than any before.</summary>
        public event Action<DMToss, bool> Scored;

        public override void OnNetworkSpawn() => Instance = this;

        public override void OnNetworkDespawn()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ServerScore(ulong client, float meters, DMToySettings settings)
        {
            if (!IsServer || !GetComponent<DMGameState>().TryGetPlayer(client, out DMPlayerEntry player))
            {
                return;
            }
            var toss = new DMToss { Name = player.Name, Meters = meters };
            bool isBest = meters > best.Value.Meters;
            if (isBest)
            {
                best.Value = toss;
            }
            ScoredRpc(client, toss, isBest);
            DMSounds.PlayForEveryone(isBest ? settings.recordSound : settings.scoredSound, DMDoll.ForClient(client) is DMDoll doll ? doll.EyePosition : Vector3.zero);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void ScoredRpc(ulong client, DMToss toss, bool isBest)
        {
            if (client == NetworkManager.LocalClientId)
            {
                DMCollection.KeepToss(toss.Meters);
            }
            Scored?.Invoke(toss, isBest);
        }
    }
}
