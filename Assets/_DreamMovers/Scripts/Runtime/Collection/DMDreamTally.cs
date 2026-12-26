using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Counts this player's dreams toward the challenges and records, on the room's state. Every machine reads it from the synced round, so
    /// nothing extra is sent. Only dreams of a run count.
    /// </summary>
    public class DMDreamTally : MonoBehaviour
    {
        readonly List<DMTally> done = new List<DMTally>();
        DMRoundState last;
        bool someoneCaught;

        void Update()
        {
            DMGameState state = DMGameState.Instance;
            if (state == null || !state.IsSpawned)
            {
                return;
            }
            DMRoundState now = state.RoundState;
            if (now == DMRoundState.Playing)
            {
                someoneCaught = (last == DMRoundState.Playing && someoneCaught) || DMCottonBall.Balls.Count > 0;
            }
            // Only for someone who was in it: not on joining a room that shows its result.
            else if (last == DMRoundState.Playing && DMWorkshop.Instance != null && DMWorkshop.Instance.IsOpen)
            {
                if (now == DMRoundState.Success)
                {
                    Count(state);
                }
                else if (now == DMRoundState.Failed)
                {
                    DMCollection.EndStreak();
                }
            }
            last = now;
        }

        void Count(DMGameState state)
        {
            done.Clear();
            done.Add(DMTally.DreamsWon);
            if (state.BrokenValue == 0)
            {
                done.Add(DMTally.DreamsUnbroken);
            }
            if (!someoneCaught)
            {
                done.Add(DMTally.DreamsUncaught);
            }
            for (int i = 0; i < state.Objectives.Count; i++)
            {
                DMTally tally = Of(state.Objectives[i].Kind);
                // Several lines of one kind (three things to carry) are one task done.
                if (state.Objectives[i].IsComplete && !done.Contains(tally))
                {
                    done.Add(tally);
                }
            }
            if (DMFavors.Instance != null && DMFavors.Instance.Current != null && DMFavors.Instance.State == DMFavorState.Kept)
            {
                done.Add(DMTally.FavorsKept);
            }
            DMCollection.Tally(done, state.CollectedValue);
        }

        static DMTally Of(DMObjectiveKind kind) => kind switch
        {
            DMObjectiveKind.Clean => DMTally.CleanTasks,
            DMObjectiveKind.Purify => DMTally.PurifyTasks,
            DMObjectiveKind.Defeat => DMTally.DefeatTasks,
            _ => DMTally.CarryTasks
        };
    }
}
