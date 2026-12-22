using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Sends one-shot effects to every machine. On the game state's object, not on the object that breaks: that one is
    /// despawned in the same moment, and a message through it could arrive after it is gone.
    /// </summary>
    public class DMRoundEffects : NetworkBehaviour
    {
        static DMRoundEffects instance;

        [Tooltip("파편 재질 (URP Particles/Simple Lit). 파편마다 색이 다르다.")]
        [SerializeField] Material shardMaterial;

        DMShardPlayer shards;

        /// <summary>This machine's shard drawer, if a room is open.</summary>
        public static DMShardPlayer Shards => instance != null ? instance.shards : null;

        public override void OnNetworkSpawn()
        {
            instance = this;
            // Built with the room, so the first antique that breaks does not hitch.
            shards = DMShardPlayer.Create(transform, shardMaterial);
        }

        public override void OnNetworkDespawn()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        /// <summary>Server: shards on every machine.</summary>
        public static void Shatter(DMShardBurstData burst)
        {
            if (instance != null && instance.IsServer)
            {
                instance.ShatterRpc(burst);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void ShatterRpc(DMShardBurstData burst) => shards.Emit(burst);
    }
}
