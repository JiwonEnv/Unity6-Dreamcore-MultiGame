using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Writes down every letter the game's own texts use, for <see cref="DMGlyphWarmup"/>. Run by the player build, so the
    /// list follows the texts by itself; Dream Movers/Update Glyph List does the same by hand.
    /// </summary>
    public static class GlyphListBuilder
    {
        public const string AssetPath = ProjectFolders.Root + "/Resources/" + DMGlyphWarmup.ResourceName + ".txt";

        /// <summary>Where texts the player reads are written: code, screens and game data.</summary>
        static readonly (string Folder, string Files)[] Sources =
        {
            ("/Scripts/Runtime", "*.cs"), ("/Art/UI", "*.uxml"), ("/Data", "*.asset"), ("/Resources", "*.asset"), ("/Resources", "*.csv"),
        };

        static readonly Regex Comment = new Regex(@"^\s*//.*$|\[Tooltip\(.*?\)\]|<!--.*?-->", RegexOptions.Multiline | RegexOptions.Compiled);
        static readonly Regex Escaped = new Regex(@"\\u([0-9A-Fa-f]{4})", RegexOptions.Compiled);

        [MenuItem("Dream Movers/Update Glyph List")]
        public static void Build()
        {
            string letters = Collect();
            if (!File.Exists(AssetPath) || File.ReadAllText(AssetPath) != letters)
            {
                File.WriteAllText(AssetPath, letters);
                AssetDatabase.ImportAsset(AssetPath);
            }
        }

        static string Collect()
        {
            var found = new SortedSet<char>(Enumerable.Range(' ' + 1, '~' - ' ').Select(c => (char)c));
            foreach ((string folder, string files) in Sources)
            {
                foreach (string path in Directory.GetFiles(ProjectFolders.Root + folder, files, SearchOption.AllDirectories))
                {
                    string text = Comment.Replace(File.ReadAllText(path), "");
                    text = Escaped.Replace(text, m => ((char)System.Convert.ToInt32(m.Groups[1].Value, 16)).ToString());
                    // Letters only the players' language and its signs: no control or private characters.
                    found.UnionWith(text.Where(c => c > '~' && !char.IsControl(c) && !char.IsWhiteSpace(c) && !char.IsSurrogate(c) && c < '\uE000'));
                }
            }
            return new string(found.ToArray());
        }
    }
}
