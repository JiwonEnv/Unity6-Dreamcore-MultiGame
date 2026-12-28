namespace DreamMovers.Editor
{
    /// <summary>A made-up crew that <see cref="GrowthRun"/> plays the workshop with. Guesses until enough real runs are written down (판 기록).</summary>
    public class GrowthCrew
    {
        public readonly string Name;
        public readonly int Players;
        /// <summary>How many of its dreams end well, 0..1.</summary>
        public readonly float Wins;
        /// <summary>Antiques put into the music box in one dream, about.</summary>
        public readonly int Brings;
        /// <summary>The share of their value lost to cracks on the way.</summary>
        public readonly float Cracks;
        /// <summary>The share of its money that goes into equipment.</summary>
        public readonly float Equipment;
        /// <summary>After how many dreams everything should be built: what the costs in the facilities are set by.</summary>
        public readonly int Least;
        public readonly int Most;

        /// <summary>One more crew is one more line.</summary>
        public static readonly GrowthCrew[] All =
        {
            new GrowthCrew("혼자, 처음", 1, 0.5f, 2, 0.25f, 0.2f, 12, 24),
            new GrowthCrew("혼자, 익숙함", 1, 0.8f, 4, 0.1f, 0.2f, 8, 14),
            new GrowthCrew("둘", 2, 0.7f, 5, 0.15f, 0.2f, 7, 14),
            new GrowthCrew("넷", 4, 0.75f, 7, 0.2f, 0.25f, 6, 12),
        };

        GrowthCrew(string name, int players, float wins, int brings, float cracks, float equipment, int least, int most)
        {
            Name = name;
            Players = players;
            Wins = wins;
            Brings = brings;
            Cracks = cracks;
            Equipment = equipment;
            Least = least;
            Most = most;
        }
    }
}
