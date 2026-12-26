using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Keeps the table of texts (Resources/DMTexts.csv) in step with the game: a new text gets a row, translations stay.
    /// Run by the player build; Dream Movers/글 모으기 does the same by hand. Columns: ko, one for each language in
    /// Resources/DMLanguages, and where the text is.
    /// </summary>
    public static class TextTableBuilder
    {
        public const string AssetPath = ProjectFolders.Root + "/Resources/" + DMTextTable.ResourceName + ".csv";
        /// <summary>The text is gone or was reworded. Its translation stays below the others until somebody deletes the row.</summary>
        const string Unused = "(안 쓰임)";
        const int MostFiles = 3;

        [MenuItem("Dream Movers/글 모으기", priority = 1)]
        public static void Build()
        {
            List<string[]> rows = Rows();
            if (!Same(rows, Current()))
            {
                // With the mark Excel needs to read Korean.
                File.WriteAllText(AssetPath, DMCsv.Write(rows), new UTF8Encoding(true));
                AssetDatabase.ImportAsset(AssetPath);
            }
            UnityEngine.Debug.Log($"[DreamMovers] {rows.Count - 1} texts in {AssetPath}");
        }

        public static bool IsUpToDate() => Same(Rows(), Current());

        /// <summary>The table as it is on the disk.</summary>
        public static List<string[]> Current() => File.Exists(AssetPath) ? DMCsv.Read(File.ReadAllText(AssetPath)) : new List<string[]>();

        /// <summary>The table as it should be.</summary>
        static List<string[]> Rows()
        {
            List<string[]> old = Current();
            string[] oldHead = old.Count > 0 ? old[0] : Array.Empty<string>();
            var translated = new Dictionary<string, string[]>();
            foreach (string[] row in old.Skip(1))
            {
                translated[row[0]] = row;
            }
            string[] languages = DMLanguages.Current.languages.Skip(1).Select(language => language.code).ToArray();
            string[] Row(string text, string where)
            {
                translated.TryGetValue(text, out string[] before);
                IEnumerable<string> others = languages.Select(code => Array.IndexOf(oldHead, code)).Select(at => at >= 0 && before != null && at < before.Length ? before[at] : "");
                return others.Prepend(text).Append(where).ToArray();
            }

            SortedDictionary<string, SortedSet<string>> texts = TextCollector.All();
            var rows = new List<string[]> { languages.Prepend(DMTextTable.KeyColumn).Append(DMTextTable.WhereColumn).ToArray() };
            // Texts of one place stand together, for whoever translates.
            rows.AddRange(texts.OrderBy(text => text.Value.Min, StringComparer.Ordinal).ThenBy(text => text.Key, StringComparer.Ordinal)
                .Select(text => Row(text.Key, string.Join(" ", text.Value.Take(MostFiles)) + (text.Value.Count > MostFiles ? " …" : ""))));
            rows.AddRange(translated.Keys.Where(text => !texts.ContainsKey(text)).OrderBy(text => text, StringComparer.Ordinal)
                .Select(text => Row(text, Unused)).Where(row => row.Skip(1).Take(languages.Length).Any(cell => cell.Length > 0)));
            return rows;
        }

        static bool Same(List<string[]> a, List<string[]> b) => a.Count == b.Count && a.Zip(b, (x, y) => x.SequenceEqual(y)).All(same => same);
    }
}
