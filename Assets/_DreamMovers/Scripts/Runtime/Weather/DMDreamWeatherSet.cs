using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The weathers there are and how often a dream has one. Drawn from the dream's seed, so the board already tells it.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Weather/Dream Weather Set (꿈의 날씨 목록)", fileName = "DMWeatherSet_New")]
    public class DMDreamWeatherSet : ScriptableObject
    {
        [Tooltip("꿈에 날씨가 있을 확률. 0이면 날씨가 없다.")]
        [Range(0f, 1f)] public float chance = 0.5f;
        public List<DMDreamWeather> weathers = new List<DMDreamWeather>();

        /// <summary>For automatic play and tests: the asset's name, "none", or null to draw as usual (also -dmweather=).</summary>
        public static string Forced { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReadForced() => Forced = DMArgs.TryGet("dmweather=", out string name) ? name
            // The other checks compare numbers with an ordinary dream's; only the long run takes what comes.
            : DMArgs.IsAutomated && !DMArgs.TryGet("dmendure=", out _) ? "none" : null;

        /// <summary>The weather of the dream with this seed, or null: an ordinary one.</summary>
        public DMDreamWeather Draw(int seed)
        {
            if (Forced != null)
            {
                return weathers.Find(w => w != null && w.name == Forced);
            }
            // Its own numbers: the same seed also draws the map and the tasks.
            var random = new System.Random(seed ^ 0x5EA5);
            float total = 0f;
            foreach (DMDreamWeather weather in weathers)
            {
                total += weather != null ? weather.weight : 0f;
            }
            if (random.NextDouble() >= chance || total <= 0f)
            {
                return null;
            }
            float at = (float)random.NextDouble() * total;
            foreach (DMDreamWeather weather in weathers)
            {
                if (weather != null && weather.weight > 0f && (at -= weather.weight) < 0f)
                {
                    return weather;
                }
            }
            return weathers.FindLast(w => w != null && w.weight > 0f);
        }

        /// <summary>For the network: 0 is none.</summary>
        public byte NumberOf(DMDreamWeather weather) => (byte)(weathers.IndexOf(weather) + 1);

        public DMDreamWeather Numbered(byte number) => number > 0 && number <= weathers.Count ? weathers[number - 1] : null;
    }
}
