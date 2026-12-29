using System;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The seconds between the host's word at the gate (<see cref="DMDreamGate"/>) and leaving for the dream, on the room's state
    /// object beside <see cref="DMWorkshop"/>: everyone sees them (<see cref="DMDepartureView"/>) and can finish what they are choosing. Alone,
    /// with 0 seconds in the rules, or without this part it goes at once.
    /// </summary>
    [RequireComponent(typeof(DMWorkshop), typeof(DMGameState))]
    public class DMDeparture : NetworkBehaviour
    {
        public static DMDeparture Instance { get; private set; }

        readonly NetworkVariable<DMQuestOffer> offer = new NetworkVariable<DMQuestOffer>();
        /// <summary>In the network's time; 0: nobody is leaving.</summary>
        readonly NetworkVariable<double> leavesAt = new NetworkVariable<double>();
        DMWorkshop workshop;
        DMGameState state;
        DMQuestChoice choice;

        public event Action Changed;

        public bool IsCounting => IsSpawned && leavesAt.Value > 0;
        public DMQuestOffer Offer => offer.Value;
        public float SecondsLeft => IsCounting ? Mathf.Max(0f, (float)(leavesAt.Value - NetworkManager.ServerTime.Time)) : 0f;

        void Awake()
        {
            workshop = GetComponent<DMWorkshop>();
            state = GetComponent<DMGameState>();
            choice = GetComponent<DMQuestChoice>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            leavesAt.OnValueChanged += OnTimeChanged;
        }

        public override void OnNetworkDespawn()
        {
            leavesAt.OnValueChanged -= OnTimeChanged;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void OnTimeChanged(double before, double now) => Changed?.Invoke();

        public bool IsLeavingFor(DMQuestOffer which) => IsCounting && offer.Value.Equals(which);

        /// <summary>Host: off to this quest in a moment, which is the chosen one from here on. False when it cannot be taken now.</summary>
        public bool Begin(int place)
        {
            if (!workshop.CanDepart(place))
            {
                return false;
            }
            if (state.Players.Count < 2 || workshop.Rules.departSeconds <= 0f)
            {
                return workshop.Depart(place);
            }
            choice?.Choose(place);
            offer.Value = workshop.Offers[place];
            leavesAt.Value = NetworkManager.ServerTime.Time + workshop.Rules.departSeconds;
            return true;
        }

        /// <summary>Host: stay after all.</summary>
        public void Cancel()
        {
            if (IsServer)
            {
                leavesAt.Value = 0;
            }
        }

        void Update()
        {
            if (!IsServer || !IsCounting)
            {
                return;
            }
            // The quest may be gone, need more friends than are left, or not be the chosen one any more.
            int place = workshop.Offers.IndexOf(offer.Value);
            if (!workshop.CanDepart(place) || (choice != null && !choice.Is(offer.Value)))
            {
                Cancel();
            }
            else if (SecondsLeft <= 0f)
            {
                Cancel();
                workshop.Depart(place);
            }
        }
    }
}
