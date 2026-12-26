using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part of the GameState prefab: players say one of a few set things (<see cref="DMPhraseSet"/>) without a microphone, also while
    /// they are caught. Only the number of the phrase is sent, so everybody reads it in their own language. Monsters do not hear it.
    /// </summary>
    [DisallowMultipleComponent]
    public class DMQuickTalk : NetworkBehaviour
    {
        /// <summary>Two messages sent apart may come in this much closer (s).</summary>
        const float Slack = 0.2f;

        [Tooltip("바퀴에 있는 말과 시간. 이 에셋에서 바꾼다.")]
        [SerializeField] DMPhraseSet set;

        readonly List<DMSaid> said = new List<DMSaid>();
        /// <summary>Server: when each player said something last.</summary>
        readonly Dictionary<ulong, float> last = new Dictionary<ulong, float>();
        float mine = float.NegativeInfinity;

        public static DMQuickTalk Instance { get; private set; }

        public DMPhraseSet Set => set;
        /// <summary>What is still up, oldest first; one a player at most.</summary>
        public IReadOnlyList<DMSaid> Said => said;

        public override void OnNetworkSpawn() => Instance = this;

        public override void OnNetworkDespawn()
        {
            said.Clear();
            last.Clear();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Update() => said.RemoveAll(s => Time.time - s.At >= set.seconds);

        /// <summary>This machine's player says it. False when there is nothing in that slot, or it is too soon.</summary>
        public bool Say(int slot)
        {
            if (!IsSpawned || set.At(slot) == null || Time.time - mine < set.cooldown)
            {
                return false;
            }
            mine = Time.time;
            SayRpc((byte)slot);
            return true;
        }

        [Rpc(SendTo.Server)]
        void SayRpc(byte slot, RpcParams rpcParams = default)
        {
            ulong who = rpcParams.Receive.SenderClientId;
            if (set.At(slot) == null || (last.TryGetValue(who, out float before) && Time.time - before < set.cooldown - Slack))
            {
                return;
            }
            last[who] = Time.time;
            HearRpc(who, slot);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void HearRpc(ulong who, byte slot)
        {
            // Whoever is muted in the list of people is muted here, too.
            if (set.At(slot) == null || DMSettings.Current.IsMuted(DMVoiceChat.PersonOf(who)))
            {
                return;
            }
            said.RemoveAll(s => s.Who == who);
            var words = new DMSaid(who, set.At(slot));
            said.Add(words);
            if (words.TryGetHead(out Vector3 head))
            {
                DMSounds.Play(set.sound, head);
            }
        }
    }
}
