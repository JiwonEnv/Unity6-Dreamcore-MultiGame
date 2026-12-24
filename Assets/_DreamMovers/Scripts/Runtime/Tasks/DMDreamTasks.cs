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

        public IReadOnlyList<DMDreamTask> Lines { get; }

        /// <param name="players">How many the map is filled for: someone who joins later does not make the list longer.</param>
        public DMDreamTasks(DMGameState state, List<DMDreamTask> lines, int players)
        {
            this.state = state;
            this.players = players;
            Lines = lines;
            state.Banked += OnBanked;
        }

        public void Dispose() => state.Banked -= OnBanked;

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

        int Delivered(string name) => delivered.TryGetValue(name, out int count) ? count : 0;

        int Delivered(DMValuableData item) => Delivered(item.displayName);

        /// <summary>Every line that can still be done, as it stands now.</summary>
        public void Measure(int playersNow, float liftKgEach, List<DMObjectiveProgress> progress)
        {
            DMStainField field = DMStainField.Instance;
            var context = new DMObjectiveContext(Mathf.Min(players, playersNow), liftKgEach * playersNow, Delivered,
                field != null ? field.Count : 0, field != null ? field.CleanedCount : 0);
            progress.Clear();
            foreach (DMDreamTask line in Lines)
            {
                if (line.Objective.Measure(line, context, out DMObjectiveProgress now))
                {
                    progress.Add(now);
                }
            }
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
