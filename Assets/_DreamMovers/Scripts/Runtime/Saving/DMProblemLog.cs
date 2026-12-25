using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamMovers
{
    /// <summary>
    /// Errors and exceptions of every run in one short file (problems.log beside the settings), to send along with a bug
    /// report: Player.log is written over by the next start. Each kind is written once a run, with its version, scene and
    /// map seed.
    /// </summary>
    public static class DMProblemLog
    {
        const long MostBytes = 512 * 1024;
        const int MostKinds = 100;

        /// <summary>How often each came up in this run, by what it says and where.</summary>
        static readonly Dictionary<string, int> Seen = new Dictionary<string, int>();
        static bool canWrite;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "problems.log");

        /// <summary>What went wrong in this run, a line each.</summary>
        public static IReadOnlyDictionary<string, int> Kinds => Seen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Listen()
        {
            Seen.Clear();
            // The tests make errors on purpose, and several players of an automatic check would write over each other.
            canWrite = !Application.isEditor && !DMArgs.IsAutomated;
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
        }

        static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning)
            {
                return;
            }
            string where = FirstLine(stack);
            string kind = where.Length > 0 ? $"{message} @ {where}" : message;
            Seen.TryGetValue(kind, out int times);
            Seen[kind] = times + 1;
            if (canWrite && times == 0 && Seen.Count <= MostKinds)
            {
                Write($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} v{Application.version} {SceneManager.GetActiveScene().name} seed {Seed} {type}\n{message}\n{stack}\n");
            }
        }

        static int Seed => DMGameState.Instance != null ? DMGameState.Instance.LevelSeed : 0;

        static string FirstLine(string stack)
        {
            foreach (string line in stack.Split('\n'))
            {
                // Its own frames of the log call say nothing.
                if (line.Length > 0 && !line.StartsWith("UnityEngine.Debug"))
                {
                    return line.Trim();
                }
            }
            return string.Empty;
        }

        static void Write(string entry)
        {
            try
            {
                if (File.Exists(FilePath) && new FileInfo(FilePath).Length > MostBytes)
                {
                    string older = FilePath + ".previous";
                    File.Delete(older);
                    File.Move(FilePath, older);
                }
                File.AppendAllText(FilePath, entry);
            }
            catch (Exception)
            {
                // Not an error of its own: that would come back here.
                canWrite = false;
            }
        }
    }
}
