using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Writes a run down: every moment in a file of its own, and its numbers as one line of runs.csv, where the runs can be
    /// compared (menu Dream Movers > 판 기록 보기). Both open in Excel.
    /// </summary>
    public static class DMRunFile
    {
        const string SummaryName = "runs.csv";
        const string RunPrefix = "run_";

        /// <summary>The columns of runs.csv. New ones at the end: older lines simply end earlier.</summary>
        public static readonly string[] Columns =
        {
            "date", "quest", "seed", "weather", "strength", "players", "result", "seconds", "suspected", "chases", "chaseCatches", "charges",
            "chargeCatches", "chasedPart", "caught", "backUp", "hidIn", "broke", "delivered", "file"
        };

        /// <summary>Tests and automatic checks write somewhere else than the player.</summary>
        public static string FolderOverride { get; set; }

        public static string Folder => FolderOverride ?? Path.Combine(Application.persistentDataPath, "RunLogs");
        public static string SummaryPath => Path.Combine(Folder, SummaryName);

        /// <param name="about">Quest, seed, weather, strength, players and result, as in <see cref="Columns"/>.</param>
        public static void Write(IReadOnlyList<DMRunLine> lines, IReadOnlyList<string> about, int keepRuns)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                DateTime now = DateTime.Now;
                string name = $"{RunPrefix}{now:yyyyMMdd_HHmmss_fff}.csv";
                File.WriteAllText(Path.Combine(Folder, name), Moments(lines), Encoding.UTF8);

                DMRunNumbers n = DMRunNumbers.Of(lines);
                var row = new List<string> { now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) };
                row.AddRange(about);
                row.AddRange(new[]
                {
                    Number(n.Seconds), $"{n.Suspected}", $"{n.Chases}", $"{n.ChaseCatches}", $"{n.Charges}", $"{n.ChargeCatches}",
                    n.ChasedPart.ToString("0.###", CultureInfo.InvariantCulture), $"{n.Caught}", $"{n.BackUp}", $"{n.HidIn}", $"{n.Broke}", $"{n.Delivered}", name
                });
                if (!File.Exists(SummaryPath))
                {
                    File.WriteAllText(SummaryPath, string.Join(",", Columns) + "\n", Encoding.UTF8);
                }
                File.AppendAllText(SummaryPath, Row(row));
                foreach (string old in Directory.GetFiles(Folder, RunPrefix + "*.csv").OrderByDescending(f => f, StringComparer.Ordinal).Skip(keepRuns))
                {
                    File.Delete(old);
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // Open in Excel, most likely. The game goes on without it.
                Debug.LogWarning($"[DreamMovers] the run could not be written down: {e.Message}");
            }
        }

        static string Moments(IReadOnlyList<DMRunLine> lines)
        {
            var text = new StringBuilder("seconds,event,player,monster,x,y,z,detail\n");
            foreach (DMRunLine line in lines)
            {
                text.Append(Row(new[]
                {
                    Number(line.Time), line.Event.ToString(), line.Player > 0 ? $"{line.Player}" : string.Empty, line.Monster,
                    Number(line.At.x), Number(line.At.y), Number(line.At.z), line.Detail
                }));
            }
            return text.ToString();
        }

        static string Number(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        /// <summary>No commas or line breaks inside a value: plain enough to be read back by splitting.</summary>
        static string Row(IEnumerable<string> values) =>
            string.Join(",", values.Select(v => (v ?? string.Empty).Replace(',', ' ').Replace('\n', ' ').Replace('\r', ' '))) + "\n";
    }
}
