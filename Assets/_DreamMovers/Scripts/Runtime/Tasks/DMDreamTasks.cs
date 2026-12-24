using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The task list of the dream being played, server only: what was drawn, what has been handed over, and how far each
    /// line is. <see cref="DMGameMode"/> syncs the result through <see cref="DMGameState"/>.
    /// </summary>
    public sealed class DMDreamTasks : IDisposable
    {
        readonly DMGameState state;
        readonly int players;
        /// <summary>By name: an antique on the map knows its name, not its data asset.</summary>
        readonly Dictionary<string, int> delivered = new Dictionary<string, int>();

        int defeated;
        int purified;

        /// <summary>How many frightened antiques the map was filled with.</summary>
        public int ScaredTotal { get; set; }

        public IReadOnlyList<DMDreamTask> Lines { get; }

        /// <param name="players">How many the map is filled for: someone who joins later does not make the list longer.</param>
        public DMDreamTasks(DMGameState state, List<DMDreamTask> lines, int players)
        {
            this.state = state;
            this.players = players;
            Lines = lines;
            state.Banked += OnBanked;
            DMMonsterHealth.Defeated += OnDefeated;
            DMFear.Calmed += OnCalmed;
        }

        public void Dispose()
        {
            state.Banked -= OnBanked;
            DMMonsterHealth.Defeated -= OnDefeated;
            DMFear.Calmed -= OnCalmed;
        }

        public bool Has(DMObjectiveKind kind)
        {
            foreach (DMDreamTask line in Lines)
            {
                if (line.Objective.Kind == kind)
                {
                    return true;
                }
            }
            return false;
        }

        void OnBanked(DMValuable item) => delivered[item.DisplayName] = Delivered(item.DisplayName) + 1;

        void OnDefeated(DMMonster monster) => defeated++;

        void OnCalmed(DMFear fear) => purified++;

        /// <summary>Gone ones count too; as many as anyone likes when some come back.</summary>
        static int MonstersTotal()
        {
            int total = 0;
            foreach (DMMonster monster in DMMonster.All)
            {
                if (monster.Health != null)
                {
                    if (monster.Health.Settings.returnAfterSeconds > 0f)
                    {
                        return int.MaxValue;
                    }
                    total++;
                }
            }
            return total;
        }

        int Delivered(string name) => delivered.TryGetValue(name, out int count) ? count : 0;

        int Delivered(DMValuableData item) => Delivered(item.displayName);

        /// <summary>Every line that can still be done, as it stands now.</summary>
        public void Measure(int playersNow, float liftKgEach, List<DMObjectiveProgress> progress)
        {
            DMStainField field = DMStainField.Instance;
            var context = new DMObjectiveContext(Mathf.Min(players, playersNow), liftKgEach * playersNow, Delivered,
                field != null ? field.Count : 0, field != null ? field.CleanedCount : 0, defeated, MonstersTotal(), purified, ScaredTotal);
            progress.Clear();
            foreach (DMDreamTask line in Lines)
            {
                if (line.Objective.Measure(line, context, out DMObjectiveProgress now))
                {
                    progress.Add(now);
                }
            }
        }

        /// <summary>How many frightened antiques to put into the map.</summary>
        public int ScaredPieces()
        {
            int count = 0;
            foreach (DMDreamTask line in Lines)
            {
                count += line.Objective.Kind == DMObjectiveKind.Purify ? line.AmountFor(players) : 0;
            }
            return count;
        }

        /// <summary>The wanted antiques to place, one entry per piece.</summary>
        public List<DMValuableData> Pieces()
        {
            var pieces = new List<DMValuableData>();
            foreach (DMDreamTask line in Lines)
            {
                for (int i = 0; line.Item != null && i < line.AmountFor(players); i++)
                {
                    pieces.Add(line.Item);
                }
            }
            return pieces;
        }
    }
}
