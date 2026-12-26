using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The titles of the last dream, one for each person, on the room's state. The server hands them out as the round is
    /// decided; everyone reads them (<see cref="DMResultView"/>). Take this part off and the result screen shows none.
    /// </summary>
    [RequireComponent(typeof(DMGameState))]
    public class DMTitles : NetworkBehaviour
    {
        [SerializeField] DMTitleSet set;

        DMGameState state;
        NetworkList<DMTitleAward> awards;

        public DMTitleSet Set => set;
        public int Count => awards.Count;
        /// <summary>Another number whenever the titles changed.</summary>
        public int Version { get; private set; }

        void Awake()
        {
            state = GetComponent<DMGameState>();
            // Not in the field: see DMGameState.
            awards = new NetworkList<DMTitleAward>();
        }

        public override void OnNetworkSpawn()
        {
            awards.OnListChanged += OnChanged;
            if (IsServer)
            {
                state.Started += Forget;
                state.Ending += HandOut;
            }
        }

        public override void OnNetworkDespawn()
        {
            awards.OnListChanged -= OnChanged;
            state.Started -= Forget;
            state.Ending -= HandOut;
        }

        void OnChanged(NetworkListEvent<DMTitleAward> change) => Version++;

        /// <summary>False for someone without one (they came after the dream).</summary>
        public bool TryGet(ulong clientId, out DMTitle title, out int amount)
        {
            title = null;
            amount = 0;
            for (int i = 0; i < awards.Count; i++)
            {
                DMTitleAward award = awards[i];
                if (award.ClientId == clientId && set != null && award.Title >= 0 && award.Title < set.titles.Count)
                {
                    title = set.titles[award.Title];
                    amount = award.Amount;
                }
            }
            return title != null;
        }

        void Forget()
        {
            DMDeeds.Clear();
            awards.Clear();
        }

        void HandOut()
        {
            awards.Clear();
            if (set == null)
            {
                return;
            }
            var people = new List<ulong>();
            for (int i = 0; i < state.Players.Count; i++)
            {
                people.Add(state.Players[i].ClientId);
            }
            foreach (DMTitleAward award in DMTitlePicker.Pick(people, set.titles, DMDeeds.Of))
            {
                awards.Add(award);
                Debug.Log($"[DreamMovers] title for client {award.ClientId}: {set.titles[award.Title].displayName} ({award.Amount})");
            }
        }
    }
}
