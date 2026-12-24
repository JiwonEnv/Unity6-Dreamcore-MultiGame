using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Cosmetics on their way to the players, on the room's state. The server draws what lies in a dream and what the
    /// antique dealer brings, and hands things out; every player keeps their own collection (<see cref="DMCollection"/>). What the crew
    /// finds or buys goes to everyone in the room, so there is nothing to quarrel over. Players tell the server what they have, so it
    /// draws something at least one of them still misses.
    /// </summary>
    public class DMCosmeticExchange : NetworkBehaviour
    {
        public static DMCosmeticExchange Instance { get; private set; }

        /// <summary>Checks and tests only: 0 draws nothing, a large number everything. 1 in the game.</summary>
        public static float Luck { get; set; } = 1f;

        [SerializeField] DMCosmeticPickup pickupPrefab;

        /// <summary>What the dealer has in the carriage now.</summary>
        NetworkList<byte> goods;
        /// <summary>Server: what each player has, as they told.</summary>
        readonly Dictionary<ulong, HashSet<byte>> collections = new Dictionary<ulong, HashSet<byte>>();
        bool dealerWasHere;
        DMRoundState lastState;

        /// <summary>The dealer's cosmetics changed.</summary>
        public event Action GoodsChanged;

        public DMCosmeticPickup PickupPrefab => pickupPrefab;
        public NetworkList<byte> Goods => goods;

        static DMCosmeticDatabase All => DMCosmeticDatabase.Current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Luck = 1f;

        void Awake() => goods = new NetworkList<byte>();

        public override void OnNetworkSpawn()
        {
            Instance = this;
            goods.OnListChanged += OnGoodsChanged;
            DMCollection.Gained += OnGained;
            DMCollection.GiveForChallenges();
            Tell();
        }

        public override void OnNetworkDespawn()
        {
            goods.OnListChanged -= OnGoodsChanged;
            DMCollection.Gained -= OnGained;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void OnGoodsChanged(NetworkListEvent<byte> change) => GoodsChanged?.Invoke();

        // ---- Every player ----

        void OnGained(DMCosmetic cosmetic, DMCosmeticWay way) => Tell();

        void Tell()
        {
            var ids = new List<byte>();
            foreach (DMCosmetic cosmetic in All.cosmetics)
            {
                if (DMCollection.Has(cosmetic))
                {
                    ids.Add(All.IdOf(cosmetic));
                }
            }
            TellRpc(ids.ToArray());
        }

        [Rpc(SendTo.Server)]
        void TellRpc(byte[] ids, RpcParams rpcParams = default) => collections[rpcParams.Receive.SenderClientId] = new HashSet<byte>(ids);

        [Rpc(SendTo.ClientsAndHost)]
        void GiveRpc(byte id, DMCosmeticWay way) => DMCollection.Add(All.Find(id), way);

        /// <summary>Anyone at the dealer's window, with the workshop's money.</summary>
        [Rpc(SendTo.Server)]
        public void BuyRpc(byte id)
        {
            DMCosmetic cosmetic = All.Find(id);
            // Two players pressing at once buy it once.
            if (cosmetic != null && DealerIsHere && goods.Contains(id) && DMWorkshop.Instance.ServerSpend(cosmetic.trader.price))
            {
                goods.Remove(id);
                ServerGive(cosmetic, DMCosmeticWay.Trader);
            }
        }

        // ---- Server ----

        static bool DealerIsHere => DMRoomFlow.InWorkshop && DMWorkshop.Instance != null && DMWorkshop.Instance.IsOpen && DMWorkshop.Instance.Status.MerchantHere;

        /// <summary>Server: into the collection of everyone in the room.</summary>
        public void ServerGive(DMCosmetic cosmetic, DMCosmeticWay way)
        {
            byte id = All.IdOf(cosmetic);
            if (IsServer && id != 0)
            {
                GiveRpc(id, way);
            }
        }

        /// <summary>Someone in the room does not have it. A player who has not told yet counts as having nothing.</summary>
        bool IsMissing(DMCosmetic cosmetic)
        {
            byte id = All.IdOf(cosmetic);
            foreach (ulong player in NetworkManager.ConnectedClientsIds)
            {
                if (!collections.TryGetValue(player, out HashSet<byte> has) || !has.Contains(id))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Server: what lies in the dream that is being filled.</summary>
        public List<DMCosmetic> ServerPickForDream(DMQuestData quest) =>
            Draw(cosmetic => cosmetic.dream.IsIn(quest) ? cosmetic.dream.chance : 0f, All.mostInDream, new System.Random(UnityEngine.Random.Range(0, int.MaxValue)));

        /// <summary>Each with its own chance, in a random order, until there are enough.</summary>
        List<DMCosmetic> Draw(Func<DMCosmetic, float> chance, int most, System.Random random)
        {
            var left = new List<DMCosmetic>(All.cosmetics);
            var drawn = new List<DMCosmetic>();
            while (left.Count > 0 && drawn.Count < most)
            {
                int at = random.Next(left.Count);
                DMCosmetic cosmetic = left[at];
                left.RemoveAt(at);
                if (cosmetic != null && random.NextDouble() < chance(cosmetic) * Luck && IsMissing(cosmetic))
                {
                    drawn.Add(cosmetic);
                }
            }
            return drawn;
        }

        void Update()
        {
            if (!IsSpawned || !IsServer)
            {
                return;
            }
            WatchDealer();
            WatchDream();
        }

        void WatchDealer()
        {
            bool here = DealerIsHere;
            if (here == dealerWasHere)
            {
                return;
            }
            dealerWasHere = here;
            goods.Clear();
            if (here)
            {
                // The same visit brings the same things when the room is opened again.
                foreach (DMCosmetic cosmetic in Draw(c => c.trader.on ? c.trader.chance : 0f, All.mostAtTrader, new System.Random(DMWorkshop.Instance.Status.RoundsPlayed * 7919 + 17)))
                {
                    goods.Add(All.IdOf(cosmetic));
                }
            }
        }

        /// <summary>The dream was just won: what somebody has in a pocket or on a thread came out with them.</summary>
        void WatchDream()
        {
            DMRoundState state = DMGameState.Instance != null ? DMGameState.Instance.RoundState : DMRoundState.Waiting;
            if (state == lastState)
            {
                return;
            }
            lastState = state;
            if (state != DMRoundState.Success)
            {
                return;
            }
            foreach (DMValuable item in DMValuable.All)
            {
                if (item is DMCosmeticPickup pickup && (pickup.IsPocketed || pickup.NumHolders > 0))
                {
                    pickup.ServerUnwrap();
                }
            }
        }
    }
}
