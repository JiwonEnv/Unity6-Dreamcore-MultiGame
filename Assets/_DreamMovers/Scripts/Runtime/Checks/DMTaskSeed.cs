using System.Linq;

namespace DreamMovers
{
    /// <summary>For the automatic runs: a map seed whose task list has these kinds, so every run plays the same tasks.</summary>
    public static class DMTaskSeed
    {
        public static int With(DMQuestData quest, params DMObjectiveKind[] kinds)
        {
            const int Tries = 500;
            for (int seed = 1; seed <= Tries; seed++)
            {
                var drawn = quest.DrawTasks(seed).Select(task => task.Objective.Kind).ToList();
                if (kinds.All(drawn.Contains))
                {
                    return seed;
                }
            }
            return 1;
        }
    }
}
