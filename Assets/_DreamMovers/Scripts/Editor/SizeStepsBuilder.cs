using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Writes UI_SizeSteps.uss: the sizes of UI_Sizes.uss once more for every text size a player can pick (110% to 200%).
    /// Styles cannot multiply, so each step is written out. The project check tells when the two no longer fit together.
    /// </summary>
    public static class SizeStepsBuilder
    {
        public const string Folder = ProjectFolders.Root + "/Art/UI/Theme";
        public const string SizesPath = Folder + "/UI_Sizes.uss";
        public const string StepsPath = Folder + "/UI_SizeSteps.uss";

        static readonly Regex Size = new Regex(@"^\s*(--dm-size-[\w-]+):\s*(\d+)px;", RegexOptions.Multiline | RegexOptions.Compiled);

        [MenuItem("Dream Movers/글자 크기 단계 다시 만들기")]
        public static void Build()
        {
            File.WriteAllText(StepsPath, Write());
            AssetDatabase.ImportAsset(StepsPath);
        }

        /// <summary>The names and sizes at 100%.</summary>
        public static Dictionary<string, int> Sizes()
        {
            var found = new Dictionary<string, int>();
            foreach (Match match in Size.Matches(File.ReadAllText(SizesPath)))
            {
                found[match.Groups[1].Value] = int.Parse(match.Groups[2].Value);
            }
            return found;
        }

        public static bool IsUpToDate() => File.Exists(StepsPath) && File.ReadAllText(StepsPath).Replace("\r\n", "\n") == Write();

        static string Write()
        {
            Dictionary<string, int> sizes = Sizes();
            var text = new StringBuilder("/* UI_Sizes.uss에서 저절로 만든 파일 (Dream Movers > 글자 크기 단계 다시 만들기). 직접 고치지 않는다. */\n");
            for (int percent = 110; percent <= 200; percent += 10)
            {
                text.Append($"\n.dm-text-{percent} {{\n");
                foreach (KeyValuePair<string, int> size in sizes)
                {
                    text.Append($"    {size.Key}: {(size.Value * percent + 50) / 100}px;\n");
                }
                text.Append("}\n");
            }
            return text.ToString();
        }
    }
}
