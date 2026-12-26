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
        [Tooltip("스스로 빛나는 조각의 재질 (URP Particles/Unlit).")]
        [SerializeField] Material sparkMaterial;
        [Tooltip("납품, 잡힘, 되살아남에 날리는 조각.")]
        [SerializeField] DMMomentLooks moments;

        DMShardPlayer shards;

        /// <summary>This machine's shard drawer, if a room is open.</summary>
        public static DMShardPlayer Shards => instance != null ? instance.shards : null;

        public override void OnNetworkSpawn()
        {
            instance = this;
            // Built with the room, so the first antique that breaks does not hitch.
            shards = DMShardPlayer.Create(transform, shardMaterial, sparkMaterial);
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

        /// <summary>Server: this moment's pieces on every machine, from inside a box (m) here.</summary>
        public static void Moment(DMMoment moment, Vector3 at, Vector3 box)
        {
            if (instance != null && instance.moments != null && instance.moments.TryBurst(moment, at, box, out DMShardBurstData burst))
            {
                Shatter(burst);
            }
        }

        /// <summary>Server: a sound on every machine (<see cref="DMSounds.PlayForEveryone"/>).</summary>
        public static void Sound(DMSoundCue cue, Vector3 position, float loudness)
        {
            if (instance != null && instance.IsServer)
            {
                instance.SoundRpc(cue, position, (byte)Mathf.RoundToInt(Mathf.Clamp01(loudness) * 255f));
            }
        }

        /// <summary>Server: something broke here; the gamepads near it shake.</summary>
        public static void Broke(Vector3 at)
        {
            if (instance != null && instance.IsServer)
            {
                instance.BrokeRpc(at);
            }
        }

        // A late or lost bump is worth nothing: no resending.
        [Rpc(SendTo.ClientsAndHost, Delivery = RpcDelivery.Unreliable)]
        void SoundRpc(DMSoundCue cue, Vector3 position, byte loudness) => DMSounds.Play(cue, position, loudness / 255f);

        [Rpc(SendTo.ClientsAndHost, Delivery = RpcDelivery.Unreliable)]
        void BrokeRpc(Vector3 at) => DMPadRumble.Broke(at);

        [Rpc(SendTo.ClientsAndHost)]
        void ShatterRpc(DMShardBurstData burst) => shards.Emit(burst);
    }
}
