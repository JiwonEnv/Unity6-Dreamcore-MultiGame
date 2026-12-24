using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Round score and dream stability, synced to every player for the HUD, plus the level seed every machine builds.
    /// Stability is the time left until the dream wakes: it runs down on its own and every banked antique drains more. Only with a
    /// time limit (<see cref="DMRoundSettings.limitTime"/>); without one the dream stays stable and lasts until it is won or lost.
    /// Spawned once per room by the first scene's server logic (<see cref="DMWaitingRoom"/>, or <see cref="DMGameMode"/> when a
    /// dream scene is played directly) and kept across scene changes. Ported from the UE5 ADMGameState.
    /// </summary>
    public class DMGameState : NetworkBehaviour
    {
        public static DMGameState Instance { get; private set; }

        [Tooltip("제한 시간을 쓰는지, 납품할 때 얼마나 줄어드는지.")]
        [SerializeField] DMRoundSettings settings;

        readonly NetworkVariable<int> collectedValue = new NetworkVariable<int>();
        /// <summary>Base value of everything that shattered, shown in the round summary.</summary>
        readonly NetworkVariable<int> brokenValue = new NetworkVariable<int>();
        /// <summary>This dream's tasks and how far along each is (measured by <see cref="DMGameMode"/>).</summary>
        NetworkList<DMObjectiveProgress> objectives;
        /// <summary>Server time when the dream wakes up. Banking pulls it earlier.</summary>
        readonly NetworkVariable<double> roundEndTime = new NetworkVariable<double>();
        /// <summary>0 without a time limit.</summary>
        readonly NetworkVariable<float> roundDuration = new NetworkVariable<float>();
        readonly NetworkVariable<DMRoundState> roundState = new NetworkVariable<DMRoundState>(DMRoundState.Preparing);
        /// <summary>The seed the server's generator settled on; clients build the same layout from it (0 = none yet).</summary>
        readonly NetworkVariable<int> levelSeed = new NetworkVariable<int>();
        /// <summary>Bumped on every restart, so a client rebuilds even when the seed stays the same (-plgseed).</summary>
        readonly NetworkVariable<int> levelBuild = new NetworkVariable<int>();
        readonly NetworkVariable<FixedString128Bytes> abortReason = new NetworkVariable<FixedString128Bytes>();
        /// <summary>Who is in the room, with the name and the clothes each picked.</summary>
        NetworkList<DMPlayerEntry> players;
        /// <summary>Every task is done and the way out is open; stays open for the rest of the round.</summary>
        readonly NetworkVariable<bool> escapeOpen = new NetworkVariable<bool>();
        /// <summary>Dolls at the escape point, and how many have to be (everyone still on their feet).</summary>
        readonly NetworkVariable<byte> escapeInside = new NetworkVariable<byte>();
        readonly NetworkVariable<byte> escapeNeeded = new NetworkVariable<byte>();
        readonly NetworkVariable<byte> roomSize = new NetworkVariable<byte>(DMSession.MaxRoomSize);
        /// <summary>What every drawn weapon of this dream shoots from, together.</summary>
        readonly NetworkVariable<byte> shotsLeft = new NetworkVariable<byte>();
        readonly NetworkVariable<byte> shotsTotal = new NetworkVariable<byte>();
        /// <summary>Solo pause: the server time the clock stands at, 0 while it runs. Not synced: nobody else is in the room.</summary>
        double clockHeldAt;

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

        /// <summary>Dreams have a time limit in this game (for the quest board; a running dream says <see cref="HasTimeLimit"/>).</summary>
        public bool LimitsTime => settings.limitTime;
        public DMRoundSettings Settings => settings;
        /// <summary>This dream wakes by itself after a while.</summary>
        public bool HasTimeLimit => roundDuration.Value > 0f;
        public float RoundDuration => roundDuration.Value;
        public int LevelSeed => levelSeed.Value;
        /// <summary>Changes whenever the server builds a new map; clients rebuild when it differs from what they built.</summary>
        public int LevelBuild => levelBuild.Value;
        public string AbortReason => abortReason.Value.ToString();

        public bool EscapeOpen => escapeOpen.Value;
        /// <summary>Slingshot buttons left for everyone in this dream, and how many it began with.</summary>
        public int ShotsLeft => shotsLeft.Value;
        public int ShotsTotal => shotsTotal.Value;

        public int EscapeInside => escapeInside.Value;
        public int EscapeNeeded => escapeNeeded.Value;

        double ClockTime => clockHeldAt > 0d ? clockHeldAt : DMNet.ServerTime;
        /// <summary>Only means something with <see cref="HasTimeLimit"/>.</summary>
        public float RemainingSeconds => roundState.Value == DMRoundState.Playing ? Mathf.Max(0f, (float)(roundEndTime.Value - ClockTime)) : 0f;

        /// <summary>1 at the start of the round, 0 when the dream wakes; always 1 without a time limit.</summary>
        public float Stability => HasTimeLimit ? RemainingSeconds / roundDuration.Value : 1f;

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

        // The list is walked with an index everywhere: NetworkList's foreach boxes an enumerator, and the dolls
        // ask every frame.

        void AddPlayer(ulong clientId)
        {
            if (IndexOf(clientId) >= 0)
            {
                return;
            }
            players.Add(new DMPlayerEntry
            {
                ClientId = clientId,
                Name = Fixed(UniqueName(DMRoomPlayers.NameFor(clientId)), clientId),
                SteamId = DMRoomPlayers.SteamIdFor(clientId),
                Look = DMRoomPlayers.LookFor(clientId)
            });
        }

        static FixedString64Bytes Fixed(string name, ulong clientId)
        {
            var result = new FixedString64Bytes();
            // Nicknames are at most 12 characters, so this fits; a failed append just leaves the default.
            return result.Append(name) == FormatError.None ? result : new FixedString64Bytes($"플레이어 {clientId + 1}");
        }

        /// <summary>Two players with one nickname (two copies on one PC, or friends who picked the same) get "곰 (2)".</summary>
        string UniqueName(string name, int except = -1)
        {
            string candidate = name;
            for (int n = 2; NameTaken(candidate, except); ++n)
            {
                candidate = $"{name} ({n})";
            }
            return candidate;
        }

        bool NameTaken(string name, int except)
        {
            for (int i = 0; i < players.Count; i++)
            {
                if (i != except && players[i].Name.ToString() == name)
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
                    players.RemoveAt(i);
                }
            }
        }

        // ---- Names and clothes ----

        /// <summary>The player's entry, if they are in the room.</summary>
        public bool TryGetPlayer(ulong clientId, out DMPlayerEntry entry)
        {
            int index = IndexOf(clientId);
            entry = index >= 0 ? players[index] : default;
            return index >= 0;
        }

        /// <summary>A player changes clothes at the wardrobe (between dreams only). Any mix goes, also one a friend wears.</summary>
        [Rpc(SendTo.Server)]
        public void WearRpc(DMLook look, RpcParams rpcParams = default)
        {
            int index = IndexOf(rpcParams.Receive.SenderClientId);
            if (index < 0 || !DMRoomFlow.InWaitingRoom || !DMWardrobeData.Current.Has(look) || players[index].Look.Equals(look))
            {
                return;
            }
            DMPlayerEntry entry = players[index];
            entry.Look = look;
            players[index] = entry;
        }

        /// <summary>A player picks another name at the wardrobe (between dreams only).</summary>
        [Rpc(SendTo.Server)]
        public void RenameRpc(FixedString64Bytes name, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            int index = IndexOf(sender);
            string clean = DMSettings.CleanNickname(name.ToString());
            if (index < 0 || !DMRoomFlow.InWaitingRoom || clean.Length == 0 || clean == DMRoomPlayers.NameFor(sender))
            {
                return;
            }
            DMRoomPlayers.SetName(sender, clean);
            DMPlayerEntry entry = players[index];
            entry.Name = Fixed(UniqueName(clean, index), sender);
            players[index] = entry;
        }

        /// <summary>The dream asks for this antique and there are not enough of it on the music box yet.</summary>
        public bool Wants(DMValuable item)
        {
            for (int i = 0; i < objectives.Count; i++)
            {
                DMObjectiveProgress task = objectives[i];
                if (task.Kind == DMObjectiveKind.Carry && !task.IsComplete && item.ShowsPrice && task.Name.Equals(item.CurrentSpec.Name))
                {
                    return true;
                }
            }
            return false;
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
            DMDoorkeeper.Memory.RoundEnded();
            collectedValue.Value = 0;
            brokenValue.Value = 0;
            objectives.Clear();
            CloseEscape();
            roundDuration.Value = 0f;
            abortReason.Value = default;
            levelSeed.Value = 0;
            roundState.Value = DMRoundState.Waiting;
        }

        /// <summary>Server: the round starts; the timer too, unless the duration is 0 (no time limit). The tasks keep what was measured while preparing until the next measurement.</summary>
        public void StartRound(float durationSeconds, int shots = 0)
        {
            shotsLeft.Value = shotsTotal.Value = (byte)Mathf.Clamp(shots, 0, byte.MaxValue);
            collectedValue.Value = 0;
            brokenValue.Value = 0;
            CloseEscape();
            clockHeldAt = 0d;
            roundEndTime.Value = DMNet.ServerTime + durationSeconds;
            roundDuration.Value = durationSeconds;
            roundState.Value = DMRoundState.Playing;
        }

        /// <summary>Server: one shot out of the dream's supply. False when there is none left.</summary>
        public bool ServerTakeShot()
        {
            if (!IsServer || shotsLeft.Value == 0)
            {
                return false;
            }
            shotsLeft.Value--;
            return true;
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

        /// <summary>How much sooner the dream ends for handing over this value (s); 0 without a time limit.</summary>
        public float DrainSeconds(int value) => HasTimeLimit ? value * settings.drainSecondsPer1000 / 1000f : 0f;

        /// <summary>Banks value and drains Drain Seconds Per 1000 of stability for every 1,000 of it.</summary>
        public void AddCollected(int value)
        {
            if (roundState.Value == DMRoundState.Playing)
            {
                collectedValue.Value += value;
                roundEndTime.Value -= DrainSeconds(value);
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

        /// <summary>Tests only: this dream has a time limit after all, with this much of it left.</summary>
        public void DebugLimitTime(float remainingSeconds)
        {
            roundDuration.Value = settings.roundSeconds;
            roundEndTime.Value = DMNet.ServerTime + remainingSeconds;
        }
    }
}
