using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Server, on the room's state: writes down what happens in a dream, to tune the monsters by numbers instead of by feeling.
    /// It only looks on: nothing in the game knows of it, so new moments are added here alone.
    /// </summary>
    [RequireComponent(typeof(DMGameState))]
    public class DMRunRecorder : MonoBehaviour
    {
        const float Every = 0.1f;
        static readonly DMTrick[] Tricks = (DMTrick[])Enum.GetValues(typeof(DMTrick));

        struct Watched
        {
            public string Name;
            public DMMonsterState State;
            /// <summary>Caught someone since it went after them.</summary>
            public bool Got;
            public bool Resting;
        }

        readonly List<DMRunLine> lines = new List<DMRunLine>();
        readonly Dictionary<DMMonster, Watched> monsters = new Dictionary<DMMonster, Watched>();
        readonly Dictionary<ulong, Vector3> down = new Dictionary<ulong, Vector3>();
        readonly HashSet<ulong> hidden = new HashSet<ulong>();
        readonly List<ulong> up = new List<ulong>();
        DMGameState state;
        float startedAt;
        float next;
        int broken;
        bool escapeOpen;
        ulong learned;
        bool recording;

        public IReadOnlyList<DMRunLine> Lines => lines;

        DMRunLogSettings Settings => state.Settings.runLog;

        /// <summary>Automatic checks write nothing, unless -dmrunlog=FOLDER asks for it.</summary>
        bool IsWanted
        {
            get
            {
                if (DMArgs.TryGet("dmrunlog=", out string folder))
                {
                    DMRunFile.FolderOverride = folder;
                }
                if (DMRunFile.FolderOverride != null)
                {
                    return true;
                }
                return Settings.enabled && !DMArgs.IsAutomated && !Application.isBatchMode && (Debug.isDebugBuild || !Settings.onlyWhileDeveloping);
            }
        }

        void Awake() => state = GetComponent<DMGameState>();

        void OnEnable()
        {
            state.Started += Begin;
            state.Ending += Finish;
            state.Banked += OnBanked;
        }

        void OnDisable()
        {
            state.Started -= Begin;
            state.Ending -= Finish;
            state.Banked -= OnBanked;
            recording = false;
        }

        void Begin()
        {
            recording = IsWanted;
            lines.Clear();
            monsters.Clear();
            down.Clear();
            hidden.Clear();
            broken = 0;
            escapeOpen = false;
            learned = DMLearning.State;
            startedAt = Time.time;
            next = 0f;
            Add(DMRunEvent.Start);
        }

        void Update()
        {
            if (!recording || Time.time < next)
            {
                return;
            }
            if (state.RoundState != DMRoundState.Playing)
            {
                // Left in the middle: half a run says nothing.
                recording = false;
                return;
            }
            next = Time.time + Every;
            LookAround();
        }

        void Finish()
        {
            if (!recording)
            {
                return;
            }
            LookAround();
            foreach (Watched watched in monsters.Values)
            {
                // It was the last catch that ended the dream.
                if (watched.Got && IsAfter(watched.State))
                {
                    Add(DMRunEvent.GotSomeone, monster: watched.Name);
                }
            }
            // Asked just before the result is known to everyone.
            bool won = DMDoll.All.Count > 0;
            Add(DMRunEvent.End, detail: won ? "Success" : "Failed");
            recording = false;
            DMWorkshop workshop = DMWorkshop.Instance;
            DMRunFile.Write(lines, new[]
            {
                workshop != null && workshop.ActiveQuest != null ? workshop.ActiveQuest.name : string.Empty, $"{state.LevelSeed}",
                state.Weather != null ? state.Weather.name : string.Empty, Strength(), $"{state.Players.Count}", won ? "Success" : "Failed"
            }, Settings.keepRuns);
        }

        void OnBanked(DMValuable item) => Add(DMRunEvent.Delivered, at: item.transform.position, detail: item.DisplayName);

        /// <summary>The caught first: a monster that has just caught someone stops being after them in the same moment.</summary>
        void LookAround()
        {
            LookAtPlayers();
            LookAtMonsters();
            if (state.BrokenValue != broken)
            {
                Add(DMRunEvent.Broke, detail: $"{state.BrokenValue - broken}");
                broken = state.BrokenValue;
            }
            if (state.EscapeOpen && !escapeOpen)
            {
                escapeOpen = true;
                Add(DMRunEvent.EscapeOpen);
            }
            LookAtLessons();
        }

        void LookAtPlayers()
        {
            foreach (DMCottonBall ball in DMCottonBall.Balls)
            {
                if (down.ContainsKey(ball.DownedClient))
                {
                    down[ball.DownedClient] = ball.transform.position;
                    continue;
                }
                down[ball.DownedClient] = ball.transform.position;
                string by = ball.Cause.Monster.ToString();
                Add(DMRunEvent.Caught, ball.DownedClient, by, ball.transform.position, ball.Cause.Why.ToString());
                MarkCatch(by, ball.transform.position);
            }
            up.Clear();
            foreach (ulong who in down.Keys)
            {
                if (DMDoll.ForClient(who) != null && DMCottonBall.ForClient(who) == null)
                {
                    up.Add(who);
                }
            }
            foreach (ulong who in up)
            {
                down.Remove(who);
                Add(DMRunEvent.BackUp, who, at: DMDoll.ForClient(who).transform.position);
            }
            foreach (DMDoll doll in DMDoll.All)
            {
                bool changed = doll.IsHiding ? hidden.Add(doll.OwnerClientId) : hidden.Remove(doll.OwnerClientId);
                if (changed)
                {
                    Add(doll.IsHiding ? DMRunEvent.HidIn : DMRunEvent.CameOut, doll.OwnerClientId, at: doll.transform.position);
                }
            }
        }

        /// <summary>Two of a kind have the same name: it was the one beside them.</summary>
        void MarkCatch(string by, Vector3 at)
        {
            DMMonster who = null;
            foreach (DMMonster monster in DMMonster.All)
            {
                if (monster.DisplayName == by && monsters.ContainsKey(monster)
                    && (who == null || (monster.transform.position - at).sqrMagnitude < (who.transform.position - at).sqrMagnitude))
                {
                    who = monster;
                }
            }
            if (who != null)
            {
                Watched watched = monsters[who];
                watched.Got = true;
                monsters[who] = watched;
            }
        }

        void LookAtMonsters()
        {
            foreach (DMMonster monster in DMMonster.All)
            {
                if (!monsters.TryGetValue(monster, out Watched watched))
                {
                    watched.Name = $"{monster.DisplayName} {monsters.Count + 1}";
                    watched.State = DMMonsterState.Idle;
                }
                DMMonsterState now = monster.State;
                if (now != watched.State)
                {
                    Vector3 at = monster.transform.position;
                    bool wasAfter = IsAfter(watched.State);
                    if (wasAfter)
                    {
                        Add(watched.Got ? DMRunEvent.GotSomeone : DMRunEvent.GotNobody, monster: watched.Name, at: at);
                    }
                    if (IsAfter(now))
                    {
                        Add(now == DMMonsterState.Charge ? DMRunEvent.Charge : DMRunEvent.Chase, monster: watched.Name, at: at, detail: WhyAfter(monster));
                    }
                    else if (IsCalm(watched.State) && (now == DMMonsterState.Suspicious || now == DMMonsterState.Wary))
                    {
                        Add(DMRunEvent.Suspected, monster: watched.Name, at: at);
                    }
                    else if (IsCalm(watched.State) && now == DMMonsterState.Alert)
                    {
                        Add(DMRunEvent.Listened, monster: watched.Name, at: at);
                    }
                    watched.State = now;
                    watched.Got = false;
                }
                bool resting = monster is DMButler { OnBreather: true };
                if (resting && !watched.Resting)
                {
                    Add(DMRunEvent.Rested, monster: watched.Name, at: monster.transform.position);
                }
                watched.Resting = resting;
                monsters[monster] = watched;
            }
        }

        /// <summary>The same reason a caught player would read.</summary>
        static string WhyAfter(DMMonster monster)
        {
            foreach (DMDoll doll in DMDoll.All)
            {
                DMCaughtWhy why = monster.WhyCaught(doll);
                if (why != DMCaughtWhy.TooClose)
                {
                    return why.ToString();
                }
            }
            return string.Empty;
        }

        static bool IsCalm(DMMonsterState now) => now == DMMonsterState.Idle || now == DMMonsterState.Patrol || now == DMMonsterState.Return;

        static bool IsAfter(DMMonsterState now) => now == DMMonsterState.Chase || now == DMMonsterState.Charge;

        void LookAtLessons()
        {
            ulong now = DMLearning.State;
            if (now == learned)
            {
                return;
            }
            foreach (DMTrick trick in Tricks)
            {
                int before = DMLearning.LevelIn(learned, trick);
                int after = DMLearning.LevelIn(now, trick);
                if (after != before)
                {
                    Add(after > before ? DMRunEvent.Learned : DMRunEvent.Forgot, detail: $"{trick} {after}");
                }
            }
            learned = now;
        }

        static string Strength() => DMStrength.Now is DMDreamStrength now ? now.name : string.Empty;

        void Add(DMRunEvent what, ulong? who = null, string monster = "", Vector3 at = default, string detail = "")
        {
            if (recording)
            {
                lines.Add(new DMRunLine { Time = Time.time - startedAt, Event = what, Player = who.HasValue ? SeatOf(who.Value) : 0, Monster = monster, At = at, Detail = detail });
            }
        }

        int SeatOf(ulong clientId)
        {
            for (int i = 0; i < state.Players.Count; i++)
            {
                if (state.Players[i].ClientId == clientId)
                {
                    return i + 1;
                }
            }
            return 0;
        }
    }
}
