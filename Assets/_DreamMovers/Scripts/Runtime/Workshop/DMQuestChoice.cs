using System;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The quest the host chose on the board, on the room's state object beside <see cref="DMWorkshop"/>. Everyone sees it; nobody
    /// leaves by it. Leaving is done at the gate (<see cref="DMDreamGate"/>). It is gone with the quest, with what the quest asks
    /// for, and with the dream.
    /// </summary>
    [RequireComponent(typeof(DMWorkshop), typeof(DMGameState))]
    public class DMQuestChoice : NetworkBehaviour
    {
        public static DMQuestChoice Instance { get; private set; }

        /// <summary>An empty key: none.</summary>
        readonly NetworkVariable<DMQuestOffer> chosen = new NetworkVariable<DMQuestOffer>();
        DMWorkshop workshop;
        DMGameState state;

        public event Action Changed;

        /// <summary>Its place on the board, or -1.</summary>
        public int Place => IsSpawned && chosen.Value.Key.Length > 0 ? workshop.Offers.IndexOf(chosen.Value) : -1;

        /// <summary>Null: none, or one this version of the game does not know.</summary>
        public DMQuestData Quest => Place >= 0 ? workshop.QuestOf(chosen.Value) : null;

        public bool Is(DMQuestOffer offer) => IsSpawned && chosen.Value.Key.Length > 0 && chosen.Value.Equals(offer);

        void Awake()
        {
            workshop = GetComponent<DMWorkshop>();
            state = GetComponent<DMGameState>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            chosen.OnValueChanged += OnChosen;
            if (IsServer)
            {
                workshop.Changed += Trim;
                workshop.Settling += OnSettling;
                state.Players.OnListChanged += OnPlayersChanged;
            }
        }

        public override void OnNetworkDespawn()
        {
            chosen.OnValueChanged -= OnChosen;
            workshop.Changed -= Trim;
            workshop.Settling -= OnSettling;
            state.Players.OnListChanged -= OnPlayersChanged;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void OnChosen(DMQuestOffer before, DMQuestOffer now) => Changed?.Invoke();

        // ---- Host ----

        /// <summary>This one, instead of the one before. False when it cannot be taken now.</summary>
        public bool Choose(int place)
        {
            if (!workshop.CanDepart(place))
            {
                return false;
            }
            chosen.Value = workshop.Offers[place];
            return true;
        }

        public void Clear()
        {
            if (IsServer)
            {
                chosen.Value = default;
            }
        }

        void Trim()
        {
            if (chosen.Value.Key.Length > 0 && (Quest == null || !Quest.IsOpenTo(workshop)))
            {
                Clear();
            }
        }

        void OnPlayersChanged(NetworkListEvent<DMPlayerEntry> change) => Trim();

        void OnSettling(DMDreamSettling dream) => Clear();
    }
}
