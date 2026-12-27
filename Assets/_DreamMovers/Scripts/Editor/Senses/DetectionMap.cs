using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// What a monster notices around it, seen from above on open floor, as the colors of a square picture. It looks forward,
    /// which is up. Asks the same settings the game asks, so it is never wrong about them.
    /// </summary>
    public static class DetectionMap
    {
        /// <summary>Seconds until noticed, from quick to slow, and their colors. Slower than the last one is as good as never.</summary>
        public static readonly (float Seconds, Color32 Color)[] Steps =
        {
            (1f, new Color32(226, 62, 62, 255)), (2f, new Color32(240, 134, 54, 255)), (4f, new Color32(240, 205, 80, 255)),
            (8f, new Color32(110, 190, 130, 255)), (16f, new Color32(70, 120, 180, 255))
        };
        public static readonly Color32 LoudColor = new Color32(226, 62, 62, 255);
        public static readonly Color32 FaintColor = new Color32(240, 205, 80, 255);
        static readonly Color32 Nothing = new Color32(38, 38, 44, 255);
        static readonly Color32 Line = new Color32(90, 90, 100, 255);
        static readonly Color32 Self = new Color32(255, 255, 255, 255);

        /// <summary>Seconds until a doll there is noticed, all of its body in view; infinite when never.</summary>
        /// <param name="aside">Degrees from where it looks.</param>
        /// <param name="spot">How easily the doll is noticed (<see cref="DMExposureSettings.Spot"/>).</param>
        public static float SecondsUntilSeen(DMMonsterProfile monster, float distance, float aside, float spot)
        {
            DMSightSettings sight = monster.sight;
            if (distance > sight.range || !sight.IsWithin(distance, aside, out float edge))
            {
                return float.PositiveInfinity;
            }
            float rate = sight.Rate(distance, sight.edgeRate.Evaluate(edge), 1f) * spot;
            return rate > 0f ? monster.awareness.spotSeconds / rate : float.PositiveInfinity;
        }

        public static Color32[] Sight(DMMonsterProfile monster, float spot, int size, float metres) =>
            Paint(size, metres, at => ColorOf(SecondsUntilSeen(monster, at.magnitude, Vector2.Angle(Vector2.up, at), spot)));

        public static Color32[] Hearing(DMHearingSettings ears, DMNoiseKind kind, float radius, int size, float metres) =>
            Paint(size, metres, at => ears.InTheOpen(kind, radius, at.magnitude) switch
            {
                DMLoudness.Loud => LoudColor,
                DMLoudness.Faint => FaintColor,
                _ => Nothing
            });

        static Color32 ColorOf(float seconds)
        {
            foreach ((float most, Color32 color) in Steps)
            {
                if (seconds <= most)
                {
                    return color;
                }
            }
            return Nothing;
        }

        /// <param name="metres">From the middle to the edge.</param>
        static Color32[] Paint(int size, float metres, System.Func<Vector2, Color32> color)
        {
            var pixels = new Color32[size * size];
            float each = metres * 2f / size;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var at = new Vector2((x + 0.5f) * each - metres, (y + 0.5f) * each - metres);
                    float distance = at.magnitude;
                    // A ring every three metres.
                    bool ring = distance > 1f && distance < metres && Mathf.Abs(distance / 3f - Mathf.Round(distance / 3f)) * 3f < each * 0.5f;
                    pixels[y * size + x] = distance < 0.3f ? Self : ring ? Line : color(at);
                }
            }
            return pixels;
        }
    }
}
