using System.Collections.Generic;
using System.Text;

namespace DreamMovers
{
    /// <summary>Reads and writes comma separated tables as Excel and Google Sheets do: "quotes" around what has commas, quotes or line breaks.</summary>
    public static class DMCsv
    {
        public static List<string[]> Read(string csv)
        {
            var rows = new List<string[]>();
            var row = new List<string>();
            var cell = new StringBuilder();
            bool quoted = false;
            for (int i = csv.Length > 0 && csv[0] == '\uFEFF' ? 1 : 0; i < csv.Length; i++)
            {
                char c = csv[i];
                if (c == '\r')
                {
                    continue;
                }
                if (quoted)
                {
                    if (c != '"')
                    {
                        cell.Append(c);
                    }
                    else if (i + 1 < csv.Length && csv[i + 1] == '"')
                    {
                        cell.Append(c);
                        i++;
                    }
                    else
                    {
                        quoted = false;
                    }
                }
                else if (c == '"')
                {
                    quoted = true;
                }
                else if (c == ',' || c == '\n')
                {
                    row.Add(cell.ToString());
                    cell.Clear();
                    if (c == '\n')
                    {
                        rows.Add(row.ToArray());
                        row.Clear();
                    }
                }
                else
                {
                    cell.Append(c);
                }
            }
            if (cell.Length > 0 || row.Count > 0)
            {
                row.Add(cell.ToString());
                rows.Add(row.ToArray());
            }
            return rows;
        }

        public static string Write(IEnumerable<string[]> rows)
        {
            var csv = new StringBuilder();
            foreach (string[] row in rows)
            {
                for (int i = 0; i < row.Length; i++)
                {
                    if (i > 0)
                    {
                        csv.Append(',');
                    }
                    csv.Append(Cell(row[i] ?? string.Empty));
                }
                csv.Append('\n');
            }
            return csv.ToString();
        }

        /// <summary>Also quotes a space at either end, which some programs drop.</summary>
        static string Cell(string text) => text.IndexOfAny(new[] { ',', '"', '\n' }) >= 0 || text != text.Trim() ? "\"" + text.Replace("\"", "\"\"") + "\"" : text;
    }
}
