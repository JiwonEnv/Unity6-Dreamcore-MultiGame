namespace DreamMovers
{
    /// <summary>The weather of the dream everyone is in, for whoever's numbers it bends. All 1 without one.</summary>
    public static class DMWeather
    {
        public static DMDreamWeather Now => DMGameState.Instance != null ? DMGameState.Instance.Weather : null;

        /// <summary>What the dream of this quest and seed will have, or null: known already on the board, the same on every machine.</summary>
        public static DMDreamWeather Of(DMQuestData quest, int seed)
        {
            DMDreamWeatherSet set = DMGameState.Instance != null ? DMGameState.Instance.Settings.weathers : null;
            return set != null && quest != null && (quest.weather || DMDreamWeatherSet.Forced != null) ? set.Draw(seed) : null;
        }

        /// <summary>How far monsters see, as a share.</summary>
        public static float Sight => Now != null ? Now.sight : 1f;
        /// <summary>How far sounds are heard, as a share.</summary>
        public static float Noise => Now != null ? Now.noise : 1f;
    }
}
