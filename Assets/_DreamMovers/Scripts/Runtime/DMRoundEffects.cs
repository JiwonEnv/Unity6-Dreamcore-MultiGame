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

        /// <summary>The same on this machine only, for what every machine sees for itself.</summary>
        public static void MomentHere(DMMoment moment, Vector3 at, Vector3 box)
        {
            if (Shards != null && instance.moments != null && instance.moments.TryBurst(moment, at, box, out DMShardBurstData burst))
            {
                Shards.Emit(burst);
            }
        }

        /// <summary>How the music box takes items in, if a room is open.</summary>
        public static DMDeliveryLook Delivery => instance != null && instance.moments != null ? instance.moments.delivery : null;

        /// <summary>Server, before the item goes: it sinks into the music box on every machine, and the moment's pieces fly out.</summary>
        /// <param name="pays">False for a friend's cotton ball: it goes in all the same, but no gold flies.</param>
        public static void Delivered(DMValuable item, bool pays = true)
        {
            if (instance != null && instance.IsServer)
            {
                instance.DeliveredRpc(item.NetworkObject, item.transform.position, item.Size, pays);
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

        /// <summary>Server: something somebody carries bumped this hard (0..1); the threads it hangs on swing.</summary>
        public static void Bumped(DMValuable item, float strength, bool cracked)
        {
            if (instance != null && instance.IsServer)
            {
                instance.BumpedRpc(item.NetworkObject, (byte)Mathf.RoundToInt(Mathf.Clamp01(strength) * 255f), cracked);
            }
        }

        // A late or lost bump is worth nothing: no resending.
        [Rpc(SendTo.ClientsAndHost, Delivery = RpcDelivery.Unreliable)]
        void SoundRpc(DMSoundCue cue, Vector3 position, byte loudness) => DMSounds.Play(cue, position, loudness / 255f);

        [Rpc(SendTo.ClientsAndHost, Delivery = RpcDelivery.Unreliable)]
        void BrokeRpc(Vector3 at) => DMPadRumble.Broke(at);

        [Rpc(SendTo.ClientsAndHost, Delivery = RpcDelivery.Unreliable)]
        void BumpedRpc(NetworkObjectReference item, byte strength, bool cracked)
        {
            if (!item.TryGet(out NetworkObject thing))
            {
                return;
            }
            foreach (DMDoll doll in DMDoll.All)
            {
                DMValuable held = doll.Grab.HeldValuable;
                if (held != null && held.NetworkObject == thing)
                {
                    doll.Grab.Jolt(strength / 255f, cracked);
                }
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void DeliveredRpc(NetworkObjectReference item, Vector3 at, Vector3 box, bool pays)
        {
            DMDeliveryLook look = Delivery;
            // Gone here already (this message and the despawn may swap): only the pieces.
            if (look == null || look.seconds <= 0f || DMExtractionZone.Instance == null || !item.TryGet(out NetworkObject thing))
            {
                Pieces(at, box, pays);
                return;
            }
            DMSinkingItem.Create(thing.gameObject, DMExtractionZone.Instance.Mouth, look, mouth => Pieces(mouth + Vector3.up * (box.y * 0.5f), box, pays));
        }

        void Pieces(Vector3 at, Vector3 box, bool pays)
        {
            if (pays && shards != null && moments != null && moments.TryBurst(DMMoment.Delivered, at, box, out DMShardBurstData burst))
            {
                shards.Emit(burst);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void ShatterRpc(DMShardBurstData burst) => shards.Emit(burst);
    }
}
