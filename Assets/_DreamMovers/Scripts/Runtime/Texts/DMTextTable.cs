using System;
using System.Collections.Generic;
using System.Text;

namespace DreamMovers
{
    /// <summary>One language of the table (Resources/DMTexts.csv): the Korean texts and what they are in it.</summary>
    public class DMTextTable
    {
        public const string ResourceName = "DMTexts";
        /// <summary>The columns that are no translation.</summary>
        public const string KeyColumn = "ko";
        public const string WhereColumn = "where";

        readonly Dictionary<string, string> texts = new Dictionary<string, string>();

        public int Count => texts.Count;

        /// <summary>The column of that name; empty cells are left out.</summary>
        public static DMTextTable Read(string csv, string language)
        {
            var table = new DMTextTable();
            List<string[]> rows = DMCsv.Read(csv);
            int column = rows.Count > 0 ? Array.IndexOf(rows[0], language) : -1;
            for (int i = 1; column >= 0 && i < rows.Count; i++)
            {
                if (rows[i].Length > column && rows[i][column].Length > 0)
                {
                    table.texts[rows[i][0]] = rows[i][column];
                }
            }
            return table;
        }

        /// <summary>
        /// A made-up language to try the screens before there is a real one: Latin letters, as long as English usually is.
        /// Whatever is still Korean on the screen then does not go through the table.
        /// </summary>
        public static DMTextTable Pretend(string csv)
        {
            var table = new DMTextTable();
            List<string[]> rows = DMCsv.Read(csv);
            for (int i = 1; i < rows.Count; i++)
            {
                table.texts[rows[i][0]] = Pretended(rows[i][0]);
            }
            return table;
        }

        /// <summary>The text itself when there is no translation.</summary>
        public string Of(string text) => texts.TryGetValue(text, out string other) ? other : text;

        /// <summary>A bit over two letters for each Korean one; {0}, {back} and tags stay.</summary>
        static string Pretended(string text)
        {
            const string letters = "etaoinshrdlucmfwyp";
            var result = new StringBuilder();
            char closing = '\0';
            int at = 0;
            foreach (char c in text)
            {
                if (closing != '\0')
                {
                    result.Append(c);
                    closing = c == closing ? '\0' : closing;
                }
                else if (c >= '\uAC00' && c <= '\uD7A3')
                {
                    int count = at % 4 == 0 ? 3 : 2;
                    for (int i = 0; i < count; i++)
                    {
                        result.Append(letters[(c + i * 7 + at) % letters.Length]);
                    }
                    at++;
                }
                else
                {
                    result.Append(c);
                    closing = c == '{' ? '}' : c == '<' ? '>' : '\0';
                }
            }
            return result.ToString();
        }
    }
}
