using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// On the room's state: the special request of the dream everyone is in. The server watches whether it is kept, everyone reads
    /// it. It never decides whether a dream is won; only what a won one pays.
    /// </summary>
    [RequireComponent(typeof(DMGameState))]
    public class DMFavors : NetworkBehaviour
    {
        readonly NetworkVariable<byte> number = new NetworkVariable<byte>();
        readonly NetworkVariable<DMFavorState> favorState = new NetworkVariable<DMFavorState>();
        readonly NetworkVariable<int> count = new NetworkVariable<int>();
        DMGameState state;

        public static DMFavors Instance { get; private set; }

        static DMFavorSet Set => DMGameState.Instance != null ? DMGameState.Instance.Settings.favors : null;

        /// <summary>Null: this dream has none.</summary>
        public DMFavor Current => Set != null ? Set.Numbered(number.Value) : null;
        public DMFavorState State => favorState.Value;
        /// <summary>Antiques brought beyond the tasks (<see cref="DMFavorRule.ExtraAntiques"/>).</summary>
        public int Count => count.Value;

        /// <summary>What a quest with this seed asks on top, or null: known already on the board, the same on every machine.</summary>
        public static DMFavor Of(DMQuestData quest, int seed) =>
            Set != null && quest != null && (quest.favors || DMFavorSet.Forced != null) ? Set.Draw(seed) : null;

        void Awake() => state = GetComponent<DMGameState>();

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                state.Banked += OnBanked;
                state.Ending += Decide;
            }
        }

        public override void OnNetworkDespawn()
        {
            state.Banked -= OnBanked;
            state.Ending -= Decide;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>Server: a new dream with this request, null for none.</summary>
        public void Begin(DMFavor favor)
        {
            number.Value = favor != null && Set != null ? Set.NumberOf(favor) : (byte)0;
            favorState.Value = DMFavorState.Open;
            count.Value = 0;
        }

        void Update()
        {
            if (IsSpawned && IsServer && state.RoundState == DMRoundState.Playing)
            {
                Watch();
            }
        }

        void Watch()
        {
            DMFavor favor = Current;
            if (favor != null && State == DMFavorState.Open && IsSpoiled(favor.rule))
            {
                favorState.Value = DMFavorState.Missed;
            }
        }

        bool IsSpoiled(DMFavorRule rule) => rule switch
        {
            DMFavorRule.NothingBroken => state.BrokenValue > 0,
            DMFavorRule.NobodyCaught => DMCottonBall.Balls.Count > 0,
            DMFavorRule.NobodyChased => DMMonster.All.Exists(monster => monster.State == DMMonsterState.Chase),
            _ => false
        };

        void OnBanked(DMValuable item)
        {
            DMFavor favor = Current;
            // What a task still wants is no extra.
            if (favor == null || favor.rule != DMFavorRule.ExtraAntiques || !item.ShowsPrice || state.Wants(item))
            {
                return;
            }
            count.Value++;
            if (count.Value >= favor.amount)
            {
                favorState.Value = DMFavorState.Kept;
            }
        }

        /// <summary>The dream is over. What happened in its last frame still counts.</summary>
        void Decide()
        {
            Watch();
            if (Current != null && State == DMFavorState.Open)
            {
                favorState.Value = Current.IsGoal ? DMFavorState.Missed : DMFavorState.Kept;
            }
        }
    }
}
