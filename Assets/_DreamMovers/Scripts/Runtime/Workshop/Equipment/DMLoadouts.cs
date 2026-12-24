using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Who takes which equipment along, on the room's state object beside <see cref="DMWorkshop"/>. Taken things still belong
    /// to the workshop until the dream is settled: then what was used up is gone, and what wears out has one dream less to
    /// go. When the rules say so, a failure costs the rest, too, but what is marked to be kept. Without this part the shelf
    /// only sells.
    /// </summary>
    [RequireComponent(typeof(DMWorkshop), typeof(DMGameState))]
    public class DMLoadouts : NetworkBehaviour
    {
        public static DMLoadouts Instance { get; private set; }

        NetworkList<DMLoadout> loadouts;
        /// <summary>Server: used up in this dream. Kept apart from the slots, so leaving the room does not bring it back.</summary>
        readonly List<DMEquipmentData> spent = new List<DMEquipmentData>();
        /// <summary>Server: what those who left in the middle of this dream had with them. Lost with the dream like everyone's.</summary>
        readonly List<DMEquipmentData> leftInDream = new List<DMEquipmentData>();
        /// <summary>Server: and the pieces of theirs that wear out.</summary>
        readonly List<(DMEquipmentData Item, int Left)> wornInDream = new List<(DMEquipmentData, int)>();
        DMWorkshop workshop;
        DMGameState state;

        public event Action Changed;

        DMEquipmentCatalog Catalog => workshop.Rules.equipment;
        int SlotCount => Catalog != null ? Mathf.Min(Catalog.perPerson, DMLoadout.Slots) : 0;

        void Awake()
        {
            loadouts = new NetworkList<DMLoadout>();
            workshop = GetComponent<DMWorkshop>();
            state = GetComponent<DMGameState>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            loadouts.OnListChanged += OnListChanged;
            if (IsServer)
            {
                workshop.Settling += OnSettling;
                workshop.StartedOver += loadouts.Clear;
                workshop.Changed += Trim;
                state.Players.OnListChanged += OnPlayersChanged;
            }
        }

        public override void OnNetworkDespawn()
        {
            loadouts.OnListChanged -= OnListChanged;
            workshop.Settling -= OnSettling;
            workshop.StartedOver -= loadouts.Clear;
            workshop.Changed -= Trim;
            state.Players.OnListChanged -= OnPlayersChanged;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void OnListChanged(NetworkListEvent<DMLoadout> change) => Changed?.Invoke();

        // ---- Anyone ----

        public DMLoadout Of(ulong client)
        {
            int index = IndexOf(client);
            return index >= 0 ? loadouts[index] : new DMLoadout { Client = client };
        }

        /// <summary>What is in this slot, or null.</summary>
        public DMEquipmentData ItemOf(ulong client, int slot)
        {
            int item = Of(client)[slot];
            return Catalog != null && item >= 0 && item < Catalog.items.Count ? Catalog.items[item] : null;
        }

        /// <summary>How many of it the players carry.</summary>
        public int TakenOf(int item)
        {
            int count = 0;
            for (int i = 0; i < loadouts.Count; i++)
            {
                count += loadouts[i].SlotOf(item) >= 0 ? 1 : 0;
            }
            return count;
        }

        public bool Carries(ulong client, int item) => Of(client).SlotOf(item) >= 0;

        public bool HasFreeSlot(ulong client) => FreeSlot(Of(client)) >= 0;

        public bool CanTake(ulong client, int item) => !Carries(client, item) && HasFreeSlot(client) && TakenOf(item) < workshop.CountOf(Catalog.items[item]);

        /// <summary>In the workshop: take it along, or put it back.</summary>
        [Rpc(SendTo.Server)]
        public void ToggleRpc(byte item, RpcParams rpc = default)
        {
            if (workshop.IsOpen && DMRoomFlow.InWorkshop)
            {
                ServerToggle(rpc.Receive.SenderClientId, item);
            }
        }

        // ---- Server ----

        public void ServerToggle(ulong client, int item)
        {
            if (!IsServer || Catalog == null || item < 0 || item >= Catalog.items.Count || Catalog.items[item] == null)
            {
                return;
            }
            DMLoadout loadout = Of(client);
            int slot = loadout.SlotOf(item);
            if (slot >= 0)
            {
                loadout[slot] = -1;
            }
            else if (CanTake(client, item))
            {
                int free = FreeSlot(loadout);
                loadout[free] = item;
                loadout.SetDreamsLeft(free, NextPiece(item));
            }
            else
            {
                return;
            }
            Store(loadout);
        }

        /// <summary>Server: it did its work.</summary>
        public void ServerMarkUsed(ulong client, int slot)
        {
            DMEquipmentData item = ItemOf(client, slot);
            if (!IsServer || item == null || item.afterUse == DMEquipmentUse.Stays)
            {
                return;
            }
            DMLoadout loadout = Of(client);
            loadout.SetUsed(slot, true);
            Store(loadout);
            if (item.afterUse == DMEquipmentUse.UsedUp)
            {
                spent.Add(item);
            }
        }

        /// <summary>The most worn piece nobody carries yet; 0 for what does not wear.</summary>
        int NextPiece(int item)
        {
            List<int> pieces = workshop.PiecesOf(Catalog.items[item]);
            for (int i = 0; i < loadouts.Count; i++)
            {
                int slot = loadouts[i].SlotOf(item);
                if (slot >= 0)
                {
                    pieces.Remove(loadouts[i].DreamsLeft(slot));
                }
            }
            return pieces.Count > 0 ? pieces[0] : 0;
        }

        /// <summary>A dream is behind them (won, lost, or it never got going): settle what they took along.</summary>
        void OnSettling(DMDreamSettling dream)
        {
            bool lost = dream.Lost && workshop.Rules.losesEquipmentOnFailure;
            dream.Gone.AddRange(spent);
            spent.Clear();
            if (lost)
            {
                dream.Gone.AddRange(leftInDream);
            }
            if (dream.Finished)
            {
                dream.Worn.AddRange(wornInDream);
            }
            leftInDream.Clear();
            wornInDream.Clear();
            for (int i = 0; i < loadouts.Count; i++)
            {
                DMLoadout loadout = loadouts[i];
                for (int slot = 0; slot < DMLoadout.Slots; slot++)
                {
                    DMEquipmentData item = ItemOf(loadout.Client, slot);
                    if (lost && IsLostOnFailure(item, loadout.IsUsed(slot)))
                    {
                        dream.Gone.Add(item);
                    }
                    else if (dream.Finished && item != null && item.Wears)
                    {
                        int left = loadout.DreamsLeft(slot);
                        dream.Worn.Add((item, left));
                        if (left <= 1)
                        {
                            loadout[slot] = -1;
                        }
                        else
                        {
                            loadout.SetDreamsLeft(slot, left - 1);
                        }
                    }
                    loadout.SetUsed(slot, false);
                }
                if (!loadout.Equals(loadouts[i]))
                {
                    loadouts[i] = loadout;
                }
            }
        }

        /// <summary>Used up things are gone anyway (<see cref="spent"/>).</summary>
        static bool IsLostOnFailure(DMEquipmentData item, bool used) => item != null && !item.keptOnFailure && !(used && item.afterUse == DMEquipmentUse.UsedUp);

        /// <summary>Nobody carries more than the workshop owns (used up, lost, or the run began again).</summary>
        void Trim()
        {
            if (Catalog == null)
            {
                return;
            }
            for (int item = 0; item < Catalog.items.Count; item++)
            {
                int left = workshop.CountOf(Catalog.items[item]);
                for (int i = 0; i < loadouts.Count; i++)
                {
                    DMLoadout loadout = loadouts[i];
                    int slot = loadout.SlotOf(item);
                    if (slot >= 0 && --left < 0)
                    {
                        loadout[slot] = -1;
                        loadouts[i] = loadout;
                    }
                }
            }
        }

        void OnPlayersChanged(NetworkListEvent<DMPlayerEntry> change)
        {
            for (int i = loadouts.Count - 1; i >= 0; i--)
            {
                if (!state.TryGetPlayer(loadouts[i].Client, out _))
                {
                    for (int slot = 0; slot < DMLoadout.Slots; slot++)
                    {
                        DMEquipmentData item = ItemOf(loadouts[i].Client, slot);
                        if (state.RoundState == DMRoundState.Playing && IsLostOnFailure(item, loadouts[i].IsUsed(slot)))
                        {
                            leftInDream.Add(item);
                        }
                        if (state.RoundState == DMRoundState.Playing && item != null && item.Wears)
                        {
                            wornInDream.Add((item, loadouts[i].DreamsLeft(slot)));
                        }
                    }
                    loadouts.RemoveAt(i);
                }
            }
        }

        int FreeSlot(DMLoadout loadout)
        {
            for (int slot = 0; slot < SlotCount; slot++)
            {
                if (loadout[slot] < 0)
                {
                    return slot;
                }
            }
            return -1;
        }

        int IndexOf(ulong client)
        {
            for (int i = 0; i < loadouts.Count; i++)
            {
                if (loadouts[i].Client == client)
                {
                    return i;
                }
            }
            return -1;
        }

        void Store(DMLoadout loadout)
        {
            int index = IndexOf(loadout.Client);
            if (index < 0)
            {
                loadouts.Add(loadout);
            }
            else
            {
                loadouts[index] = loadout;
            }
        }
    }
}
