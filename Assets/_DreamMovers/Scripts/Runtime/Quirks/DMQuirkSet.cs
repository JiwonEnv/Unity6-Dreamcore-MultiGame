using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The quirks there are and how often an antique has one. Drawn from the dream's seed.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Quirks/Quirk Set (버릇 목록)", fileName = "DMQuirkSet_New")]
    public class DMQuirkSet : ScriptableObject
    {
        [Tooltip("골동품 하나에 버릇이 있을 확률. 0이면 버릇이 없다. 할 일로 정해진 것과 겁먹은 것에는 붙지 않는다.")]
        [Range(0f, 1f)] public float chance = 0.25f;
        [Tooltip("새것은 맨 뒤에 넣는다.")]
        public List<DMQuirk> quirks = new List<DMQuirk>();

        /// <summary>For automatic play and tests: the asset's name (every antique has it), "none", or null to draw as usual (also -dmquirk=).</summary>
        public static string Forced { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReadForced() => Forced = DMArgs.TryGet("dmquirk=", out string name) ? name
            // As with the weather: only the long run takes what comes.
            : DMArgs.IsAutomated && !DMArgs.TryGet("dmendure=", out _) ? "none" : null;

        /// <summary>For the next antique, or null: an ordinary one.</summary>
        public DMQuirk Draw(System.Random random)
        {
            if (Forced != null)
            {
                return quirks.Find(q => q != null && q.name == Forced);
            }
            float total = 0f;
            foreach (DMQuirk quirk in quirks)
            {
                total += quirk != null ? quirk.weight : 0f;
            }
            if (random.NextDouble() >= chance || total <= 0f)
            {
                return null;
            }
            float at = (float)random.NextDouble() * total;
            foreach (DMQuirk quirk in quirks)
            {
                if (quirk != null && quirk.weight > 0f && (at -= quirk.weight) < 0f)
                {
                    return quirk;
                }
            }
            return quirks.FindLast(q => q != null && q.weight > 0f);
        }

        /// <summary>For the network: 0 is none.</summary>
        public byte NumberOf(DMQuirk quirk) => (byte)(quirks.IndexOf(quirk) + 1);

        public DMQuirk Numbered(byte number) => number > 0 && number <= quirks.Count ? quirks[number - 1] : null;
    }
}
