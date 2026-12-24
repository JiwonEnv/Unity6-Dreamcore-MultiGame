using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Saves of the player's progress as JSON: written whole or not at all, and a file that cannot be read is set aside,
    /// never overwritten. What to call it in the log is up to the caller.
    /// </summary>
    public static class DMSafeFile
    {
        /// <summary>Files that could neither be read nor moved: leave them alone and play without saving.</summary>
        static readonly HashSet<string> Untouchable = new HashSet<string>();

        /// <summary>A new one when there is no file, or none that can be read.</summary>
        /// <param name="problem">Why what was read is no good, null when it is.</param>
        public static T Load<T>(string path, string what, Func<T, string> problem) where T : class, new()
        {
            if (!File.Exists(path))
            {
                return new T();
            }
            try
            {
                var save = JsonUtility.FromJson<T>(File.ReadAllText(path));
                string why = save == null ? "it is empty" : problem(save);
                if (why == null)
                {
                    return save;
                }
                SetAside(path, what, why);
            }
            catch (Exception e)
            {
                SetAside(path, what, e.Message);
            }
            return new T();
        }

        public static void Write(string path, object save, string what)
        {
            if (Untouchable.Contains(path))
            {
                return;
            }
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                // Whole or not at all: a crash while writing leaves the old file.
                string fresh = path + ".new";
                File.WriteAllText(fresh, JsonUtility.ToJson(save, true));
                if (File.Exists(path))
                {
                    File.Replace(fresh, path, null);
                }
                else
                {
                    File.Move(fresh, path);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[DreamMovers] {what} could not be saved: {e.Message}");
            }
        }

        static void SetAside(string path, string what, string why)
        {
            string aside = $"{path}.{DateTime.Now:yyyyMMdd_HHmmss}.bak";
            try
            {
                File.Move(path, aside);
                Debug.LogWarning($"[DreamMovers] {what} could not be read ({why}); kept as {aside}");
            }
            catch (Exception e)
            {
                Untouchable.Add(path);
                Debug.LogWarning($"[DreamMovers] {what} could not be read ({why}) nor set aside, so nothing is saved until the game restarts: {e.Message}");
            }
        }
    }
}
