using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace DreamMovers.Editor
{
    /// <summary>One line of a file written by <see cref="DMRunFile"/> (a run, or a moment of one), read by the names of the columns.</summary>
    public class RunLogRow
    {
        readonly Dictionary<string, string> values = new Dictionary<string, string>();

        public static List<RunLogRow> ReadAll(string path)
        {
            var rows = new List<RunLogRow>();
            if (!File.Exists(path))
            {
                return rows;
            }
            // Also while Excel has it open.
            using var reader = new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
            string[] columns = reader.ReadLine()?.Split(',') ?? Array.Empty<string>();
            while (reader.ReadLine() is string line)
            {
                var row = new RunLogRow();
                string[] parts = line.Split(',');
                for (int i = 0; i < Math.Min(columns.Length, parts.Length); i++)
                {
                    row.values[columns[i]] = parts[i];
                }
                rows.Add(row);
            }
            return rows;
        }

        public string Text(string column) => values.TryGetValue(column, out string value) ? value : string.Empty;

        public float Number(string column) => float.TryParse(Text(column), NumberStyles.Float, CultureInfo.InvariantCulture, out float value) ? value : 0f;
    }
}
