using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Which quest on the board each player would like, on the room's state object beside <see cref="DMWorkshop"/>. Only
    /// something for the others to read: the host still decides. One wish each; gone with the quest, the player or the dream.
    /// Without this part the board has no such button.
    /// </summary>
    [RequireComponent(typeof(DMWorkshop), typeof(DMGameState))]
    public class DMQuestWishes : NetworkBehaviour
    {
        public static DMQuestWishes Instance { get; private set; }

        NetworkList<DMQuestWish> wishes;
        DMWorkshop workshop;
        DMGameState state;

        public event Action Changed;

        /// <summary>Alone there is nobody to tell.</summary>
        public bool IsUseful => state.Players.Count > 1;
        public int Count => wishes.Count;

        void Awake()
        {
            wishes = new NetworkList<DMQuestWish>();
            workshop = GetComponent<DMWorkshop>();
            state = GetComponent<DMGameState>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            wishes.OnListChanged += OnListChanged;
            if (IsServer)
            {
                workshop.Changed += Trim;
                workshop.Settling += OnSettling;
                state.Players.OnListChanged += OnPlayersChanged;
            }
        }

        public override void OnNetworkDespawn()
        {
            wishes.OnListChanged -= OnListChanged;
            workshop.Changed -= Trim;
            workshop.Settling -= OnSettling;
            state.Players.OnListChanged -= OnPlayersChanged;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void OnListChanged(NetworkListEvent<DMQuestWish> change) => Changed?.Invoke();

        // ---- Anyone ----

        public bool Has(ulong client, DMQuestOffer offer) => wishes.Contains(new DMQuestWish { Client = client, Offer = offer });

        /// <summary>The names of those who would like it, in the order they said so.</summary>
        public List<string> NamesFor(DMQuestOffer offer)
        {
            var names = new List<string>();
            for (int i = 0; i < wishes.Count; i++)
            {
                if (wishes[i].Offer.Equals(offer) && state.TryGetPlayer(wishes[i].Client, out DMPlayerEntry player))
                {
                    names.Add(player.Name.ToString());
                }
            }
            return names;
        }

        /// <summary>In the workshop: this one, not the one before; or none any more.</summary>
        [Rpc(SendTo.Server)]
        public void ToggleRpc(DMQuestOffer offer, RpcParams rpc = default)
        {
            if (workshop.IsOpen && DMRoomFlow.InWorkshop)
            {
                ServerToggle(rpc.Receive.SenderClientId, offer);
            }
        }

        // ---- Server ----

        public void ServerToggle(ulong client, DMQuestOffer offer)
        {
            if (!IsServer || !Hangs(offer))
            {
                return;
            }
            bool had = Has(client, offer);
            Forget(wish => wish.Client == client);
            if (!had)
            {
                wishes.Add(new DMQuestWish { Client = client, Offer = offer });
            }
        }

        bool Hangs(DMQuestOffer offer) => workshop.Offers.Contains(offer);

        void Trim() => Forget(wish => !Hangs(wish.Offer));

        void OnPlayersChanged(NetworkListEvent<DMPlayerEntry> change) => Forget(wish => !state.TryGetPlayer(wish.Client, out _));

        void OnSettling(DMDreamSettling dream) => Forget(wish => true);

        void Forget(Predicate<DMQuestWish> which)
        {
            for (int i = wishes.Count - 1; i >= 0; i--)
            {
                if (which(wishes[i]))
                {
                    wishes.RemoveAt(i);
                }
            }
        }
    }
}
