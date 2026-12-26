using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The special requests there are and how often a quest has one. Drawn from the dream's seed, so the board already tells it.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Favors/Special Request Set (특별 부탁 목록)", fileName = "DMFavorSet_New")]
    public class DMFavorSet : ScriptableObject
    {
        [Tooltip("의뢰에 특별 부탁이 붙을 확률. 0이면 부탁이 없다.")]
        [Range(0f, 1f)] public float chance = 0.5f;
        [Tooltip("새것은 맨 뒤에 넣는다.")]
        public List<DMFavor> favors = new List<DMFavor>();

        /// <summary>For automatic play and tests: the asset's name, "none", or null to draw as usual (also -dmfavor=).</summary>
        public static string Forced { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReadForced() => Forced = DMArgs.TryGet("dmfavor=", out string name) ? name
            // As with the weather: only the long run takes what comes.
            : DMArgs.IsAutomated && !DMArgs.TryGet("dmendure=", out _) ? "none" : null;

        /// <summary>The request for the dream with this seed, or null.</summary>
        public DMFavor Draw(int seed) => Forced != null
            ? favors.Find(f => f != null && f.name == Forced)
            // Its own numbers: the same seed also draws the map, the tasks and the weather.
            : DMWeighted.Pick(favors, f => f.weight, chance, new System.Random(seed ^ 0xFA70));

        /// <summary>For the network: 0 is none.</summary>
        public byte NumberOf(DMFavor favor) => (byte)(favors.IndexOf(favor) + 1);

        public DMFavor Numbered(byte number) => number > 0 && number <= favors.Count ? favors[number - 1] : null;
    }
}
