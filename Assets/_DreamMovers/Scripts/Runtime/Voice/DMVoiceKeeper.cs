using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Host: remembers a little of what is said in a dream, on the room's state object, for monsters that speak with a
    /// player's voice (<see cref="DMMimicAbility"/>, as Mirage for Lethal Company does). Only players who said yes are
    /// kept (each machine tells the host its own answer, <see cref="DMSettings.LetsVoiceBeMimicked"/>), only while a dream
    /// is on and they stand in it, only in memory; it is all dropped with the dream, or at once when they take it back.
    /// </summary>
    [RequireComponent(typeof(DMGameState))]
    public class DMVoiceKeeper : NetworkBehaviour
    {
        public static DMVoiceKeeper Instance { get; private set; }

        [SerializeField] DMVoiceMemorySettings settings;

        /// <summary>Monsters of this room may do it at all: the game's own switch, and what the host picked for the room.</summary>
        readonly NetworkVariable<bool> isOn = new NetworkVariable<bool>();
        readonly HashSet<ulong> allowed = new HashSet<ulong>();
        DMVoiceMemory memory;
        bool told;

        public bool IsOn => IsSpawned && isOn.Value;
        public DMVoiceMemorySettings Settings => settings;
        /// <summary>Host only.</summary>
        public DMVoiceMemory Memory => memory;

        /// <summary>Host: this player's voice is being kept right now.</summary>
        public bool Keeps(ulong speaker) => IsServer && isOn.Value && allowed.Contains(speaker)
            && DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.ForClient(speaker) != null;

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                memory = new DMVoiceMemory(settings);
                isOn.Value = settings.enabled && DMSession.AllowVoiceMimic;
                NetworkManager.OnClientDisconnectCallback += Forget;
            }
            DMSettings.Changed += Tell;
            told = false;
            Tell();
        }

        public override void OnNetworkDespawn()
        {
            DMSettings.Changed -= Tell;
            if (NetworkManager != null)
            {
                NetworkManager.OnClientDisconnectCallback -= Forget;
            }
            allowed.Clear();
            memory?.Clear();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>Every machine: tells the host whether this player's voice may be kept, whenever that changes.</summary>
        void Tell()
        {
            bool may = DMSettings.Current.LetsVoiceBeMimicked;
            if (IsSpawned && may != told)
            {
                told = may;
                AllowRpc(may);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        void AllowRpc(bool may, RpcParams rpc = default)
        {
            ulong who = rpc.Receive.SenderClientId;
            if (may)
            {
                allowed.Add(who);
            }
            else
            {
                Forget(who);
            }
        }

        void Forget(ulong clientId)
        {
            allowed.Remove(clientId);
            memory.Forget(clientId);
        }

        /// <summary>Host: a piece of someone's voice came through.</summary>
        public void Note(ulong speaker, byte[] packed, int length, byte micVolume, float seconds, float level)
        {
            if (Keeps(speaker))
            {
                memory.Add(speaker, packed, length, micVolume, Time.time, seconds, level, MomentOf(DMDoll.ForClient(speaker)));
            }
        }

        DMVoiceMoment MomentOf(DMDoll speaker)
        {
            DMVoiceMoment moment = DMVoiceMoments.Of(speaker, settings.closeMeters);
            foreach (DMDoll other in DMDoll.All)
            {
                if (other != speaker && memory.SecondsQuiet(other.OwnerClientId, Time.time) <= settings.answerWithin
                    && (other.transform.position - speaker.transform.position).sqrMagnitude <= settings.closeMeters * settings.closeMeters)
                {
                    return moment | DMVoiceMoment.Answering;
                }
            }
            return moment;
        }

        void Update()
        {
            if (!IsServer || memory == null || memory.IsEmpty)
            {
                return;
            }
            if (DMGameState.Instance == null || DMGameState.Instance.RoundState != DMRoundState.Playing)
            {
                memory.Clear();
                return;
            }
            memory.Tick(Time.time);
        }
    }
}
