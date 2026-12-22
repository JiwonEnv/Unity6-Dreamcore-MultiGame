using System;
using System.IO;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Reads and writes the workshop's save beside the settings file (so -dmprofile and the tests, which move that one,
    /// never touch the player's progress). A file that cannot be read is set aside, never overwritten.
    /// </summary>
    public static class DMWorkshopSaveFile
    {
        /// <summary>A file here could neither be read nor moved: leave it alone and play without saving.</summary>
        static string untouchable;

        public static string FilePath => Path.ChangeExtension(DMSettings.FilePath, null) + "_workshop.json";

        public static DMWorkshopSave Load()
        {
            string path = FilePath;
            if (!File.Exists(path))
            {
                return new DMWorkshopSave();
            }
            try
            {
                var save = JsonUtility.FromJson<DMWorkshopSave>(File.ReadAllText(path));
                if (save != null && save.version > 0 && save.version <= DMWorkshopSave.CurrentVersion)
                {
                    save.version = DMWorkshopSave.CurrentVersion;
                    return save;
                }
                SetAside(path, $"version {(save != null ? save.version : 0)} is not known here");
            }
            catch (Exception e)
            {
                SetAside(path, e.Message);
            }
            return new DMWorkshopSave();
        }

        public static void Write(DMWorkshopSave save)
        {
            string path = FilePath;
            if (path == untouchable)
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
                Debug.LogWarning($"[DreamMovers] workshop progress could not be saved: {e.Message}");
            }
        }

        static void SetAside(string path, string why)
        {
            string aside = $"{path}.{DateTime.Now:yyyyMMdd_HHmmss}.bak";
            try
            {
                File.Move(path, aside);
                Debug.LogWarning($"[DreamMovers] workshop save could not be read ({why}); kept as {aside}");
            }
            catch (Exception e)
            {
                untouchable = path;
                Debug.LogWarning($"[DreamMovers] workshop save could not be read ({why}) nor set aside, so nothing is saved until the game restarts: {e.Message}");
            }
        }
    }
}
