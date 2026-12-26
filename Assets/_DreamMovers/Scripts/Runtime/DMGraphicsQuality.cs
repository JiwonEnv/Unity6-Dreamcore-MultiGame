using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The quality levels a player can pick. What each one draws is in the project's quality settings and the render pipeline
    /// asset there (Settings/PC_…_RPAsset); saved by name, so levels can be added in between.
    /// </summary>
    public static class DMGraphicsQuality
    {
        public const string Default = "High";

        static readonly (string Level, string Label)[] Levels = { ("Low", DMText.Of("낮음")), ("Medium", DMText.Of("보통")), (Default, DMText.Of("높음")) };

        public static IEnumerable<string> Names => Levels.Select(l => l.Level);
        public static List<string> Labels => Levels.Select(l => l.Label).ToList();
        public static string NameAt(int index) => Levels[Mathf.Clamp(index, 0, Levels.Length - 1)].Level;

        /// <summary>Where a saved name stands in the list; one that is not known (any more) is the default.</summary>
        public static int IndexOf(string level)
        {
            int index = Array.FindIndex(Levels, l => l.Level == level);
            return index >= 0 ? index : Array.FindIndex(Levels, l => l.Level == Default);
        }

        public static void Apply(string level)
        {
            int wanted = Array.IndexOf(QualitySettings.names, NameAt(IndexOf(level)));
            if (wanted >= 0 && wanted != QualitySettings.GetQualityLevel())
            {
                QualitySettings.SetQualityLevel(wanted, true);
            }
        }
    }
}
