using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The run between dreams, on the room's state object (it lives across scenes). The host keeps the book
    /// (<see cref="DMWorkshopBook"/>) and saves it after every change; everyone sees the synced copy and asks through the
    /// RPCs below. Remove this part and dreams simply end in the waiting room again.
    /// </summary>
    public class DMWorkshop : NetworkBehaviour, IDMMerchantStock, IDMMerchantTill, IDMQuestContext
    {
        public static DMWorkshop Instance { get; private set; }

        [SerializeField] DMWorkshopRules rules;

        readonly NetworkVariable<DMWorkshopStatus> status = new NetworkVariable<DMWorkshopStatus>();
        readonly NetworkVariable<DMQuestOffer> goingTo = new NetworkVariable<DMQuestOffer>();
        readonly NetworkVariable<DMRoundSettlement> lastRound = new NetworkVariable<DMRoundSettlement>();
        /// <summary>Whole seconds, so it is sent once a second at most.</summary>
        readonly NetworkVariable<ushort> merchantSeconds = new NetworkVariable<ushort>();
        NetworkList<DMStoredEntry> stock;
        NetworkList<DMQuestOffer> offers;
        /// <summary>One entry per facility in the rules, in their order.</summary>
        NetworkList<byte> levels;
        /// <summary>How many of each item in the equipment catalog, in its order.</summary>
        NetworkList<byte> equipment;
        /// <summary>The quilt on the wall, the oldest patch first.</summary>
        NetworkList<DMPatchEntry> patches;

        readonly List<DMMerchantItem> items = new List<DMMerchantItem>();
        readonly List<DMStoredItem> loot = new List<DMStoredItem>();
        readonly System.Random random = new System.Random();
        DMWorkshopBook book;
        DMGameState state;

        /// <summary>Anything the screens show changed.</summary>
        public event Action Changed;
        public event Action StockChanged;
        public event Action MoneyChanged;
        public event Action PatchesChanged;
        /// <summary>Server: a dream is behind them, what they took along is settled.</summary>
        public event Action<DMDreamSettling> Settling;
        /// <summary>Server: a fresh run; nothing of the old one is left.</summary>
        public event Action StartedOver;

        public DMWorkshopRules Rules => rules;
        public DMWorkshopStatus Status => status.Value;
        public DMRoundSettlement LastRound => lastRound.Value;
        /// <summary>Until the merchant comes, or while he is here until he goes, as "2:05". Empty when there is nothing to wait for.</summary>
        public string MerchantTime => merchantSeconds.Value > 0 ? $"{merchantSeconds.Value / 60}:{merchantSeconds.Value % 60:00}" : string.Empty;
        /// <summary>A run is under way: a dream that ends leads to the workshop.</summary>
        public bool IsOpen => status.Value.Open;
        public NetworkList<DMStoredEntry> Stock => stock;
        public NetworkList<DMQuestOffer> Offers => offers;
        public NetworkList<DMPatchEntry> Patches => patches;

        /// <summary>Server: the quest the current dream was started with (none when a dream scene is played directly).</summary>
        public DMQuestData ActiveQuest { get; private set; }
        /// <summary>The quest they are off to, or in; everyone knows it. No key: none (<see cref="QuestOf(DMQuestOffer)"/> is null then).</summary>
        public DMQuestOffer GoingTo => goingTo.Value;
        public int ActiveSeed { get; private set; }

        // ---- What the merchant's screen and the conditions ask for ----

        public IReadOnlyList<DMMerchantItem> Items => items;
        public int Money => status.Value.Money;
        public int PriceOf(in DMMerchantItem item) => rules.PriceOf(item);
        public int Reputation => status.Value.Reputation;
        public int PlayerCount => DMGameState.Instance != null ? DMGameState.Instance.Players.Count : 1;

        /// <summary>How hard the dreams are; null when the rules have no such list.</summary>
        public DMDreamStrength Strength => rules.strengths != null ? rules.strengths.At(status.Value.Strength) : null;
        public bool HasStrengthChoice => rules.strengths != null && rules.strengths.HasChoice;

        public int LevelOf(DMFacilityData facility)
        {
            int index = rules.facilities.IndexOf(facility);
            return index >= 0 && index < levels.Count ? levels[index] : 0;
        }

        public int CountOf(DMEquipmentData item)
        {
            int index = rules.equipment != null ? rules.equipment.items.IndexOf(item) : -1;
            return index >= 0 && index < equipment.Count ? equipment[index] : 0;
        }

        /// <summary>For how many dreams more, the coming one included, this lies on the shelf for free. 0: it does not.</summary>
        public int FreeDreamsLeft(DMEquipmentData item) => rules.IsFree(item) ? Mathf.Max(0, rules.freeDreams - status.Value.RoundsPlayed) : 0;

        public DMQuestData QuestOf(DMQuestOffer offer) => rules.questBoard != null ? rules.questBoard.Find(offer.Key.ToString()) : null;

        /// <summary>The dream a patch is from; null when the quest is gone from the game.</summary>
        public DMQuestData QuestOf(DMPatchEntry patch) => rules.questBoard != null && patch.Quest < rules.questBoard.Quests.Count ? rules.questBoard.Quests[patch.Quest] : null;
        public DMDreamStrength StrengthOf(DMPatchEntry patch) => rules.strengths != null ? rules.strengths.At(patch.Strength) : null;

        void Awake()
        {
            stock = new NetworkList<DMStoredEntry>();
            offers = new NetworkList<DMQuestOffer>();
            levels = new NetworkList<byte>();
            equipment = new NetworkList<byte>();
            patches = new NetworkList<DMPatchEntry>();
            state = GetComponent<DMGameState>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            status.OnValueChanged += OnStatusChanged;
            stock.OnListChanged += OnStockChanged;
            offers.OnListChanged += OnOffersChanged;
            levels.OnListChanged += OnLevelsChanged;
            equipment.OnListChanged += OnLevelsChanged;
            patches.OnListChanged += OnPatchesChanged;
            if (IsServer)
            {
                state.Banked += OnBanked;
                state.Players.OnListChanged += OnPlayersChanged;
            }
            ReadStock();
        }

        public override void OnNetworkDespawn()
        {
            if (IsOpen && book != null)
            {
                // The merchant's clock is only written along with other changes: keep what has passed since.
                DMWorkshopSaveFile.Write(book.Save);
            }
            status.OnValueChanged -= OnStatusChanged;
            stock.OnListChanged -= OnStockChanged;
            offers.OnListChanged -= OnOffersChanged;
            levels.OnListChanged -= OnLevelsChanged;
            equipment.OnListChanged -= OnLevelsChanged;
            patches.OnListChanged -= OnPatchesChanged;
            state.Banked -= OnBanked;
            state.Players.OnListChanged -= OnPlayersChanged;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void OnStatusChanged(DMWorkshopStatus before, DMWorkshopStatus now)
        {
            if (before.Money != now.Money)
            {
                MoneyChanged?.Invoke();
            }
            Changed?.Invoke();
        }

        void OnStockChanged(NetworkListEvent<DMStoredEntry> change)
        {
            ReadStock();
            StockChanged?.Invoke();
            Changed?.Invoke();
        }

        void OnOffersChanged(NetworkListEvent<DMQuestOffer> change) => Changed?.Invoke();

        void OnLevelsChanged(NetworkListEvent<byte> change) => Changed?.Invoke();

        void OnPatchesChanged(NetworkListEvent<DMPatchEntry> change) => PatchesChanged?.Invoke();

        void ReadStock()
        {
            items.Clear();
            for (int i = 0; i < stock.Count; i++)
            {
                items.Add(stock[i].ToMerchantItem());
            }
        }

        // ---- Server: the places ----

        /// <summary>The waiting room is up: no run under way, but show what can be gone on with.</summary>
        public void EnterWaitingRoom()
        {
            ActiveQuest = null;
            goingTo.Value = default;
            loot.Clear();
            book ??= new DMWorkshopBook(rules, DMWorkshopSaveFile.Load());
            Publish(false);
        }

        /// <summary>The workshop is up: go on with the saved run, or begin one.</summary>
        public void EnterWorkshop()
        {
            ActiveQuest = null;
            goingTo.Value = default;
            loot.Clear();
            book ??= new DMWorkshopBook(rules, DMWorkshopSaveFile.Load());
            if (!book.Save.started)
            {
                book.StartOver();
                StartedOver?.Invoke();
            }
            // A dream that was called off never got to its settlement; after one that did, nothing is left to settle.
            SettleEquipment(new DMDreamSettling());
            book.GiveFree();
            Publish(true);
            // Quests that no longer exist (an asset was removed) do not hang on the board as blanks.
            book.Save.offers.RemoveAll(offer => rules.questBoard == null || rules.questBoard.Find(offer.quest) == null);
            if (!HasOpenQuest)
            {
                RollOffers();
            }
            Commit();
        }

        bool HasOpenQuest => book.Save.offers.Exists(offer => rules.questBoard.Find(offer.quest) is DMQuestData quest && quest.IsOpenTo(this));

        /// <summary>Someone left, and nothing on the board can be done by the ones still here: hang up new quests.</summary>
        void OnPlayersChanged(NetworkListEvent<DMPlayerEntry> change)
        {
            if (Trading && state.Players.Count > 0 && rules.questBoard != null && !HasOpenQuest)
            {
                RollOffers();
                Commit();
            }
        }

        void OnBanked(DMValuable valuable)
        {
            if (IsOpen)
            {
                loot.Add(DMStoredItem.From(valuable));
            }
        }

        /// <summary>The dream is over. A full game over closes the run, so the room goes back to the waiting room.</summary>
        public void FinishRound(bool success)
        {
            if (!IsServer || !IsOpen)
            {
                return;
            }
            var dream = new DMDreamSettling { Finished = true, Lost = !success };
            SettleEquipment(dream);
            DMRoundSettlement result = book.FinishRound(success, loot, ActiveQuest, DMWeather.Of(ActiveQuest, ActiveSeed), KeptFavor);
            result.ToolsHome = Kinds(dream.Home);
            result.ToolsLost = Kinds(dream.LeftBehind);
            loot.Clear();
            ActiveQuest = null;
            if (result.GameOver != DMGameOverReason.None)
            {
                Debug.Log($"[DreamMovers] full game over after {result.Round} rounds: {result.GameOver}");
                book = new DMWorkshopBook(rules, new DMWorkshopSave());
                lastRound.Value = result;
                DMWorkshopSaveFile.Write(book.Save);
                Publish(false);
                return;
            }
            lastRound.Value = result;
            Publish(true);
            RollOffers();
            Commit();
        }

        static DMFavor KeptFavor => DMFavors.Instance != null && DMFavors.Instance.State == DMFavorState.Kept ? DMFavors.Instance.Current : null;

        /// <summary>Which things of the equipment catalog, a bit for each place in it (<see cref="DMRoundSettlement"/>).</summary>
        uint Kinds(List<DMEquipmentData> items)
        {
            uint kinds = 0;
            foreach (DMEquipmentData item in items)
            {
                int place = rules.equipment.items.IndexOf(item);
                kinds |= place >= 0 ? 1u << place : 0u;
            }
            return kinds;
        }

        void SettleEquipment(DMDreamSettling dream)
        {
            Settling?.Invoke(dream);
            dream.UsedUp.ForEach(book.Lose);
            dream.Taken.ForEach(book.Lose);
            dream.Home.ForEach(book.Give);
        }

        void RollOffers()
        {
            if (rules.questBoard != null)
            {
                rules.questBoard.Roll(this, random, book.Save.offers);
            }
        }

        void Commit()
        {
            DMWorkshopSaveFile.Write(book.Save);
            Publish(true);
        }

        /// <summary>Copies the book into the synced values; what did not change sends nothing.</summary>
        void Publish(bool open)
        {
            Match(stock, book.Save.items, DMStoredEntry.From);
            Match(offers, book.Save.offers, offer => new DMQuestOffer { Key = new FixedString64Bytes(offer.quest), Seed = offer.seed });
            Match(levels, rules.facilities, facility => (byte)book.LevelOf(facility));
            if (rules.equipment != null)
            {
                Match(equipment, rules.equipment.items, item => (byte)Mathf.Min(book.CountOf(item), byte.MaxValue));
            }
            Match(patches, book.Save.patches, EntryOf);
            status.Value = book.Status(open);
            ShowMerchantTime();
        }

        DMPatchEntry EntryOf(DMSavedPatch patch)
        {
            int quest = -1;
            for (int i = 0; rules.questBoard != null && i < rules.questBoard.Quests.Count; i++)
            {
                if (rules.questBoard.Quests[i] != null && rules.questBoard.Quests[i].name == patch.quest)
                {
                    quest = i;
                }
            }
            return new DMPatchEntry
            {
                Quest = quest >= 0 ? (byte)quest : DMPatchEntry.Unknown,
                Strength = (byte)(rules.strengths != null ? rules.strengths.IndexOf(patch.strength) : 0)
            };
        }

        void ShowMerchantTime() => merchantSeconds.Value = (ushort)Mathf.Clamp(Mathf.CeilToInt(book.MerchantSeconds), 0, ushort.MaxValue);

        /// <summary>Server: the merchant's visit runs while everyone is in the workshop (not in a solo pause, where time stands).</summary>
        void Update()
        {
            if (!IsSpawned || !IsServer || !Trading)
            {
                return;
            }
            if (book.PassTime(Time.deltaTime))
            {
                Commit();
            }
            else
            {
                ShowMerchantTime();
            }
        }

        static void Match<TSaved, TSynced>(NetworkList<TSynced> list, List<TSaved> wanted, Func<TSaved, TSynced> convert)
            where TSynced : unmanaged, IEquatable<TSynced>
        {
            while (list.Count > wanted.Count)
            {
                list.RemoveAt(list.Count - 1);
            }
            for (int i = 0; i < wanted.Count; i++)
            {
                TSynced value = convert(wanted[i]);
                if (i >= list.Count)
                {
                    list.Add(value);
                }
                else if (!list[i].Equals(value))
                {
                    list[i] = value;
                }
            }
        }

        // ---- Anyone in the workshop ----

        /// <summary>Asks the host to sell these. True: asked; the stock changes once the host agreed.</summary>
        public bool Sell(IReadOnlyList<int> itemIds)
        {
            if (!status.Value.MerchantHere || itemIds.Count == 0)
            {
                return false;
            }
            var ids = new int[itemIds.Count];
            for (int i = 0; i < ids.Length; i++)
            {
                ids[i] = itemIds[i];
            }
            SellRpc(ids);
            return true;
        }

        bool Trading => IsOpen && DMRoomFlow.InWorkshop;

        /// <summary>Server: pays for something the workshop itself does not keep. False when there is not enough.</summary>
        public bool ServerSpend(int amount)
        {
            if (!IsServer || !Trading || !book.Spend(amount))
            {
                return false;
            }
            Commit();
            return true;
        }

        [Rpc(SendTo.Server)]
        void SellRpc(int[] ids)
        {
            if (Trading && book.Sell(ids))
            {
                Commit();
            }
        }

        [Rpc(SendTo.Server)]
        public void PayBillRpc()
        {
            if (Trading && book.PayBill())
            {
                Commit();
            }
        }

        [Rpc(SendTo.Server)]
        public void RepairRpc(byte facility, byte fromLevel)
        {
            // Two players pressing at once buy one level, not two.
            if (Trading && facility < rules.facilities.Count && book.LevelOf(rules.facilities[facility]) == fromLevel && book.Repair(rules.facilities[facility]))
            {
                Commit();
            }
        }

        [Rpc(SendTo.Server)]
        public void RepairWithRpc(byte facility, byte fromLevel, int[] ids)
        {
            if (Trading && facility < rules.facilities.Count && book.LevelOf(rules.facilities[facility]) == fromLevel && book.RepairWith(rules.facilities[facility], ids))
            {
                Commit();
            }
        }

        [Rpc(SendTo.Server)]
        public void BuyRpc(byte item)
        {
            if (Trading && rules.equipment != null && item < rules.equipment.items.Count && book.Buy(rules.equipment.items[item], this))
            {
                Commit();
            }
        }

        // ---- Host only ----

        /// <summary>Host: off to this quest's dream. False when the bill is open, a condition is not met or someone is not ready.</summary>
        public bool Depart(int offer)
        {
            return CanDepart(offer) && LeaveFor(QuestOf(offers[offer]), offers[offer].Seed);
        }

        /// <summary>Host: nothing in the workshop keeps them from this quest.</summary>
        public bool CanDepart(int offer) => IsServer && Trading && offer >= 0 && offer < offers.Count && status.Value.Bill == 0
            && QuestOf(offers[offer]) is DMQuestData quest && quest.IsOpenTo(this);

        bool LeaveFor(DMQuestData quest, int seed)
        {
            ActiveQuest = quest;
            ActiveSeed = seed;
            goingTo.Value = new DMQuestOffer { Key = new FixedString64Bytes(quest.name), Seed = seed };
            lastRound.Value = default;
            if (DMRoomFlow.StartDream(quest.DreamScene))
            {
                return true;
            }
            ActiveQuest = null;
            goingTo.Value = default;
            return false;
        }

        /// <summary>Host: the next strength for the dreams to come.</summary>
        public void NextStrength()
        {
            if (IsServer && Trading && HasStrengthChoice)
            {
                book.NextStrength();
                Commit();
            }
        }

        /// <summary>Host: throw this run away and begin again.</summary>
        public bool StartOver()
        {
            if (!IsServer || !Trading)
            {
                return false;
            }
            book.StartOver();
            StartedOver?.Invoke();
            lastRound.Value = default;
            Publish(true);
            RollOffers();
            Commit();
            return true;
        }

        /// <summary>Tests and automatic play only.</summary>
        public DMWorkshopBook DebugBook => book;

        /// <summary>Tests and automatic play only: shows and saves what was changed in <see cref="DebugBook"/>.</summary>
        public void DebugCommit() => Commit();

        /// <summary>Automatic play only: the result screen with these numbers.</summary>
        public void DebugShow(DMRoundSettlement result) => lastRound.Value = result;

        /// <summary>Automatic play only: off to this quest, whatever it asks for.</summary>
        public bool DebugDepart(string quest, int seed)
        {
            DMQuestData chosen = rules.questBoard.Quests.FirstOrDefault(q => q.name == quest);
            return IsServer && Trading && chosen != null && LeaveFor(chosen, seed);
        }
    }
}
