using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Round score and dream stability, synced to every player for the HUD, plus the level seed every machine builds.
    /// Stability is the time left until the dream wakes: it runs down on its own and every banked antique drains more.
    /// Spawned once per room by the first scene's server logic (<see cref="DMWaitingRoom"/>, or <see cref="DMGameMode"/> when a
    /// dream scene is played directly) and kept across scene changes. Ported from the UE5 ADMGameState.
    /// </summary>
    public class DMGameState : NetworkBehaviour
    {
        public static DMGameState Instance { get; private set; }

        [Tooltip("Seconds of stability lost per 1,000 value banked: taking memories out makes the dream fade faster.")]
        [SerializeField, Min(0f)] float drainSecondsPer1000 = 20f;

        readonly NetworkVariable<int> collectedValue = new NetworkVariable<int>();
        /// <summary>Base value of everything that shattered, shown in the round summary.</summary>
        readonly NetworkVariable<int> brokenValue = new NetworkVariable<int>();
        /// <summary>This dream's tasks and how far along each is (measured by <see cref="DMGameMode"/>).</summary>
        NetworkList<DMObjectiveProgress> objectives;
        /// <summary>Server time when the dream wakes up. Banking pulls it earlier.</summary>
        readonly NetworkVariable<double> roundEndTime = new NetworkVariable<double>();
        readonly NetworkVariable<float> roundDuration = new NetworkVariable<float>();
        readonly NetworkVariable<DMRoundState> roundState = new NetworkVariable<DMRoundState>(DMRoundState.Preparing);
        /// <summary>The seed the server's generator settled on; clients build the same layout from it (0 = none yet).</summary>
        readonly NetworkVariable<int> levelSeed = new NetworkVariable<int>();
        /// <summary>Bumped on every restart, so a client rebuilds even when the seed stays the same (-plgseed).</summary>
        readonly NetworkVariable<int> levelBuild = new NetworkVariable<int>();
        readonly NetworkVariable<FixedString128Bytes> abortReason = new NetworkVariable<FixedString128Bytes>();
        /// <summary>Who is in the room: the nickname each sent when joining, their character, whether they are done choosing.</summary>
        NetworkList<DMPlayerEntry> players;
        /// <summary>Every task is done and the way out is open; stays open for the rest of the round.</summary>
        readonly NetworkVariable<bool> escapeOpen = new NetworkVariable<bool>();
        /// <summary>Dolls at the escape point, and how many have to be (everyone still on their feet).</summary>
        readonly NetworkVariable<byte> escapeInside = new NetworkVariable<byte>();
        readonly NetworkVariable<byte> escapeNeeded = new NetworkVariable<byte>();
        readonly NetworkVariable<byte> roomSize = new NetworkVariable<byte>(DMSession.MaxRoomSize);
        /// <summary>Solo pause: the server time the clock stands at, 0 while it runs. Not synced: nobody else is in the room.</summary>
        double clockHeldAt;

        /// <summary>How long a player may take to choose a character before they are made ready with the one they have.</summary>
        public const float ChooseSeconds = 60f;

        public int CollectedValue => collectedValue.Value;
        /// <summary>How many people fit in this room (chosen when it was made).</summary>
        public int RoomSize => roomSize.Value;
        public int BrokenValue => brokenValue.Value;
        public DMRoundState RoundState => roundState.Value;
        public NetworkList<DMObjectiveProgress> Objectives => objectives;

        /// <summary>The dream has tasks and every one of them is complete.</summary>
        public bool AreObjectivesComplete
        {
            get
            {
                for (int i = 0; i < objectives.Count; i++)
                {
                    if (!objectives[i].IsComplete)
                    {
                        return false;
                    }
                }
                return objectives.Count > 0;
            }
        }

        /// <summary>The progress of this dream's task of that kind, if it has one.</summary>
        public bool TryGetObjective(DMObjectiveKind kind, out DMObjectiveProgress progress)
        {
            for (int i = 0; i < objectives.Count; i++)
            {
                if (objectives[i].Kind == kind)
                {
                    progress = objectives[i];
                    return true;
                }
            }
            progress = default;
            return false;
        }
        public float RoundDuration => roundDuration.Value;
        public int LevelSeed => levelSeed.Value;
        /// <summary>Changes whenever the server builds a new map; clients rebuild when it differs from what they built.</summary>
        public int LevelBuild => levelBuild.Value;
        public string AbortReason => abortReason.Value.ToString();

        public bool EscapeOpen => escapeOpen.Value;
        public int EscapeInside => escapeInside.Value;
        public int EscapeNeeded => escapeNeeded.Value;

        double ClockTime => clockHeldAt > 0d ? clockHeldAt : DMNet.ServerTime;
        public float RemainingSeconds => roundState.Value == DMRoundState.Playing ? Mathf.Max(0f, (float)(roundEndTime.Value - ClockTime)) : 0f;

        /// <summary>1 at the start of the round, 0 when the dream wakes.</summary>
        public float Stability => roundDuration.Value > 0f ? RemainingSeconds / roundDuration.Value : 0f;

        public NetworkList<DMPlayerEntry> Players => players;

        void Awake()
        {
            // Not in field initializers: a NetworkList holds native memory, and Unity also runs those for the prefab
            // itself, where nothing would ever free it.
            objectives = new NetworkList<DMObjectiveProgress>();
            players = new NetworkList<DMPlayerEntry>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                roomSize.Value = (byte)DMSession.MaxPlayers;
                NetworkManager.OnClientConnectedCallback += AddPlayer;
                NetworkManager.OnClientDisconnectCallback += RemovePlayer;
                foreach (ulong clientId in NetworkManager.ConnectedClientsIds)
                {
                    AddPlayer(clientId);
                }
            }
        }

        public override void OnNetworkDespawn()
        {
            if (NetworkManager != null)
            {
                NetworkManager.OnClientConnectedCallback -= AddPlayer;
                NetworkManager.OnClientDisconnectCallback -= RemovePlayer;
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // The list is walked with an index everywhere: NetworkList's foreach boxes an enumerator, and dolls and the
        // select screen ask every frame.

        void AddPlayer(ulong clientId)
        {
            if (IndexOf(clientId) >= 0)
            {
                return;
            }
            string name = UniqueName(DMSession.NameFor(clientId));
            var fixedName = new FixedString64Bytes();
            // Nicknames are at most 12 characters, so this fits; a failed append just leaves the default.
            if (fixedName.Append(name) != FormatError.None)
            {
                fixedName = new FixedString64Bytes($"플레이어 {clientId + 1}");
            }
            // Everyone gets a free character at once (no two alike), then picks another in the waiting room if they like.
            // A room holds at most as many players as there are characters, so one is always free.
            int character = Mathf.Max(0, DMCharacters.FirstFree(c => OwnerOf(c) != NoOwner));
            ulong steamId = DMSession.SteamIdFor(clientId);
            // Someone who dropped out gets their clothes back, and their character unless another player took it meanwhile
            // (then they choose again).
            bool known = DMSession.Memory.TryRecall(DMRoomMemory.KeyFor(steamId, DMSession.NameFor(clientId)), out DMPlayerEntry before);
            bool back = known && OwnerOf(before.Character) == NoOwner;
            players.Add(new DMPlayerEntry
            {
                ClientId = clientId,
                Name = fixedName,
                SteamId = steamId,
                Character = back ? before.Character : (byte)character,
                Outfit = known ? before.Outfit : (byte)0,
                Hat = known ? before.Hat : (byte)0,
                Ready = back,
                ChooseUntil = DMNet.ServerTime + ChooseSeconds
            });
        }

        /// <summary>Two players with one nickname (two copies on one PC, or friends who picked the same) get "곰 (2)".</summary>
        string UniqueName(string name)
        {
            string candidate = name;
            for (int n = 2; NameTaken(candidate); ++n)
            {
                candidate = $"{name} ({n})";
            }
            return candidate;
        }

        bool NameTaken(string name)
        {
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].Name.ToString() == name)
                {
                    return true;
                }
            }
            return false;
        }

        void RemovePlayer(ulong clientId)
        {
            for (int i = players.Count - 1; i >= 0; --i)
            {
                if (players[i].ClientId == clientId)
                {
                    DMSession.Memory.Remember(DMRoomMemory.KeyFor(players[i].SteamId, players[i].Name.ToString()), players[i], !DMRoomFlow.InWaitingRoom);
                    players.RemoveAt(i);
                }
            }
        }

        // ---- Characters ----

        public const ulong NoOwner = ulong.MaxValue;

        /// <summary>The player's entry, if they are in the room.</summary>
        public bool TryGetPlayer(ulong clientId, out DMPlayerEntry entry)
        {
            int index = IndexOf(clientId);
            entry = index >= 0 ? players[index] : default;
            return index >= 0;
        }

        /// <summary>The character a player plays (-1 when not in the list yet).</summary>
        public int CharacterOf(ulong clientId) => TryGetPlayer(clientId, out DMPlayerEntry entry) ? entry.Character : -1;

        /// <summary>Who plays this character (<see cref="NoOwner"/> when nobody does).</summary>
        public ulong OwnerOf(int character)
        {
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].Character == character)
                {
                    return players[i].ClientId;
                }
            }
            return NoOwner;
        }

        /// <summary>Everyone is done choosing (a dream may start).</summary>
        public bool EveryoneReady
        {
            get
            {
                for (int i = 0; i < players.Count; i++)
                {
                    if (!players[i].Ready)
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        /// <summary>
        /// A player asks for a character. The server takes requests one at a time, so when two ask for the same one at
        /// once the first gets it and the second keeps theirs (and sees it taken). Only while choosing, in the waiting room.
        /// </summary>
        [Rpc(SendTo.Server)]
        public void PickCharacterRpc(byte character, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            int index = IndexOf(sender);
            if (index < 0 || !DMCharacters.IsValid(character) || !DMRoomFlow.InWaitingRoom)
            {
                return;
            }
            DMPlayerEntry entry = players[index];
            ulong owner = OwnerOf(character);
            if (entry.Ready || (owner != NoOwner && owner != sender) || entry.Character == character)
            {
                return;
            }
            entry.Character = character;
            players[index] = entry;
        }

        /// <summary>A player is done choosing: the character is theirs for the rest of the room (no going back).</summary>
        [Rpc(SendTo.Server)]
        public void ConfirmCharacterRpc(RpcParams rpcParams = default)
        {
            int index = IndexOf(rpcParams.Receive.SenderClientId);
            if (index < 0 || players[index].Ready)
            {
                return;
            }
            DMPlayerEntry entry = players[index];
            entry.Ready = true;
            players[index] = entry;
        }

        /// <summary>A player changes clothes at the wardrobe (waiting room only; the character itself never changes there).</summary>
        [Rpc(SendTo.Server)]
        public void SetOutfitRpc(byte outfit, byte hat, RpcParams rpcParams = default)
        {
            int index = IndexOf(rpcParams.Receive.SenderClientId);
            if (index < 0 || outfit >= DMCharacters.OutfitCount || hat >= DMCharacters.HatCount || !DMRoomFlow.InWaitingRoom)
            {
                return;
            }
            DMPlayerEntry entry = players[index];
            if (entry.Outfit == outfit && entry.Hat == hat)
            {
                return;
            }
            entry.Outfit = outfit;
            entry.Hat = hat;
            players[index] = entry;
        }

        /// <summary>
        /// Server, once the waiting room is up: whoever is still choosing gets the full time from now, not from when
        /// they connected (loading, or a dream scene played directly first, would otherwise have used it up).
        /// </summary>
        public void RestartChoosingClock()
        {
            double until = DMNet.ServerTime + ChooseSeconds;
            for (int i = 0; i < players.Count; i++)
            {
                DMPlayerEntry entry = players[i];
                if (!entry.Ready)
                {
                    entry.ChooseUntil = until;
                    players[i] = entry;
                }
            }
        }

        int IndexOf(ulong clientId)
        {
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].ClientId == clientId)
                {
                    return i;
                }
            }
            return -1;
        }

        void Update()
        {
            // Server, waiting room: whoever is still choosing when their time runs out keeps the character they have,
            // so one player away from the keyboard cannot hold the room back.
            if (!IsSpawned || !IsServer || !DMRoomFlow.InWaitingRoom)
            {
                return;
            }
            double now = DMNet.ServerTime;
            for (int i = 0; i < players.Count; i++)
            {
                DMPlayerEntry entry = players[i];
                if (!entry.Ready && now >= entry.ChooseUntil)
                {
                    entry.Ready = true;
                    players[i] = entry;
                }
            }
        }

        // ---- Server ----

        /// <summary>Server: a new map is being prepared (restart): scores reset, timer stopped.</summary>
        public void Prepare(int seed)
        {
            collectedValue.Value = 0;
            brokenValue.Value = 0;
            objectives.Clear();
            CloseEscape();
            roundDuration.Value = 0f;
            abortReason.Value = default;
            roundState.Value = DMRoundState.Preparing;
            levelSeed.Value = seed;
            levelBuild.Value++;
        }

        /// <summary>Server: back in the waiting room. No map, so no seed: a dream scene opened next waits for its new one.</summary>
        public void EnterWaiting()
        {
            DMSession.Memory.RoundEnded();
            collectedValue.Value = 0;
            brokenValue.Value = 0;
            objectives.Clear();
            CloseEscape();
            roundDuration.Value = 0f;
            abortReason.Value = default;
            levelSeed.Value = 0;
            roundState.Value = DMRoundState.Waiting;
        }

        /// <summary>Server: the timer starts. The tasks keep what was measured while preparing until the next measurement.</summary>
        public void StartRound(float durationSeconds)
        {
            collectedValue.Value = 0;
            brokenValue.Value = 0;
            CloseEscape();
            clockHeldAt = 0d;
            roundEndTime.Value = DMNet.ServerTime + durationSeconds;
            roundDuration.Value = durationSeconds;
            roundState.Value = DMRoundState.Playing;
        }

        /// <summary>
        /// Server: the tasks as just measured. Only while preparing or playing, so the summary shows them as the round
        /// ended. Entries are written only when they changed, so clients get no traffic for a task that did not move.
        /// </summary>
        public void SetObjectives(List<DMObjectiveProgress> measured)
        {
            if (roundState.Value != DMRoundState.Playing && roundState.Value != DMRoundState.Preparing)
            {
                return;
            }
            // The set of tasks is fixed for a dream; a different count means a new set, so start the list over.
            if (objectives.Count != measured.Count)
            {
                objectives.Clear();
            }
            for (int i = 0; i < measured.Count; i++)
            {
                if (i >= objectives.Count)
                {
                    objectives.Add(measured[i]);
                }
                else if (!objectives[i].Equals(measured[i]))
                {
                    objectives[i] = measured[i];
                }
            }
        }

        /// <summary>Server: an antique was handed over during the round, still as it was (its value counts already).</summary>
        public event System.Action<DMValuable> Banked;

        /// <summary>Server: an antique was handed over.</summary>
        public void Bank(DMValuable valuable)
        {
            AddCollected(valuable.CurrentValue);
            if (roundState.Value == DMRoundState.Playing)
            {
                Banked?.Invoke(valuable);
            }
        }

        /// <summary>Banks value and drains Drain Seconds Per 1000 of stability for every 1,000 of it.</summary>
        public void AddCollected(int value)
        {
            if (roundState.Value == DMRoundState.Playing)
            {
                collectedValue.Value += value;
                roundEndTime.Value -= value * drainSecondsPer1000 / 1000f;
            }
        }

        public void AddBroken(int value)
        {
            if (roundState.Value == DMRoundState.Playing)
            {
                brokenValue.Value += value;
            }
        }

        /// <summary>Server: the way out opens (once per round).</summary>
        public void OpenEscape()
        {
            if (roundState.Value == DMRoundState.Playing)
            {
                escapeOpen.Value = true;
            }
        }

        /// <summary>Server: how many dolls are at the escape point, of how many needed. Unchanged numbers send nothing.</summary>
        public void SetEscapeCount(int inside, int needed)
        {
            escapeInside.Value = (byte)inside;
            escapeNeeded.Value = (byte)needed;
        }

        void CloseEscape()
        {
            escapeOpen.Value = false;
            escapeInside.Value = 0;
            escapeNeeded.Value = 0;
        }

        /// <summary>
        /// Solo pause: the stability clock stands still. The network clock runs on, so on resuming the round's end moves
        /// back by as long as it stood.
        /// </summary>
        public void HoldClock(bool hold)
        {
            if (!IsSpawned || !IsServer || hold == clockHeldAt > 0d)
            {
                return;
            }
            if (hold)
            {
                clockHeldAt = DMNet.ServerTime;
                return;
            }
            roundEndTime.Value += DMNet.ServerTime - clockHeldAt;
            clockHeldAt = 0d;
        }

        public void EndRound(DMRoundState result)
        {
            if (roundState.Value == DMRoundState.Playing)
            {
                roundState.Value = result;
            }
        }

        /// <summary>Server: only from Preparing.</summary>
        public void AbortRound(string reason)
        {
            if (roundState.Value == DMRoundState.Preparing)
            {
                abortReason.Value = new FixedString128Bytes(reason.Length > 120 ? reason.Substring(0, 120) : reason);
                roundState.Value = DMRoundState.Aborted;
            }
        }

        /// <summary>Tests only: take stability away without banking anything.</summary>
        public void DebugDrainStability(float seconds) => roundEndTime.Value -= seconds;
    }
}
