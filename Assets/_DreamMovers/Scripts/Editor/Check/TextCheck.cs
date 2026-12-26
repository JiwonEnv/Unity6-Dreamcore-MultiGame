using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Can every text of the game be shown in another language: no Korean in the code beside <see cref="DMText"/>, the
    /// table in step with the game, translations with the same {0} and {back} as the Korean, and nothing missing in a
    /// language that players can choose.
    /// </summary>
    static class TextCheck
    {
        static readonly Regex Hole = new Regex(@"\{[^{}]*\}", RegexOptions.Compiled);

        public static void Run(ProjectCheckReport report)
        {
            foreach ((string file, CodeText text) in TextCollector.Code().Where(found => !found.Text.IsMarked))
            {
                report.Fail($"{file}:{text.Line}: 글 \"{text.Text}\"이(가) 표를 거치지 않아요. DMText.Of(\"…\") 또는 DMText.With($\"…\")로 감싸 주세요", AssetDatabase.LoadAssetAtPath<MonoScript>(file));
            }
            var table = AssetDatabase.LoadAssetAtPath<UnityEngine.TextAsset>(TextTableBuilder.AssetPath);
            if (!TextTableBuilder.IsUpToDate())
            {
                report.Fail("글이 바뀌었는데 글 표(DMTexts.csv)가 예전 것이에요. 메뉴 Dream Movers > 글 모으기를 눌러 주세요", table);
                return;
            }
            List<string[]> rows = TextTableBuilder.Current();
            foreach (DMLanguage language in DMLanguages.Current.languages.Skip(1))
            {
                int column = Array.IndexOf(rows[0], language.code);
                foreach (string[] row in rows.Skip(1).Where(row => row[column].Length > 0 && !Holes(row[0]).SequenceEqual(Holes(row[column]))))
                {
                    report.Fail($"{language.label}: \"{row[0]}\"의 번역에 {{ }} 자리가 원래 글과 달라요: \"{row[column]}\"", table);
                }
                int missing = rows.Skip(1).Count(row => row[column].Length == 0);
                if (language.ready && missing > 0)
                {
                    report.Fail($"{language.label}: 고를 수 있게 켜져 있는데 번역이 {missing}개 비어 있어요", table);
                }
            }
        }

        /// <summary>In any order: another language may turn the sentence around.</summary>
        static IEnumerable<string> Holes(string text) => Hole.Matches(text).Cast<Match>().Select(hole => hole.Value).OrderBy(hole => hole, StringComparer.Ordinal);
    }
}
