using System;
using System.IO;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Where pictures go: a folder of their own beside the saves, one PNG each, named by the time.</summary>
    public static class DMPhotoFiles
    {
        static string folder;

        /// <summary>Automated runs put theirs somewhere else.</summary>
        public static string Folder
        {
            get => folder ?? Path.Combine(Application.persistentDataPath, "Photos");
            set => folder = value;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => folder = null;

        /// <summary>False when the disk does not take it (full, no permission); the reason is in the log.</summary>
        public static bool TrySave(byte[] png, DateTime taken, out string path)
        {
            path = null;
            try
            {
                Directory.CreateDirectory(Folder);
                string name = taken.ToString("yyyy-MM-dd_HH-mm-ss", System.Globalization.CultureInfo.InvariantCulture);
                path = Path.Combine(Folder, name + ".png");
                for (int i = 2; File.Exists(path); i++)
                {
                    path = Path.Combine(Folder, $"{name}_{i}.png");
                }
                File.WriteAllBytes(path, png);
                return true;
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[DreamMovers] the picture was not saved: {problem.Message}");
                return false;
            }
        }

        public static void OpenFolder()
        {
            if (Directory.Exists(Folder))
            {
                Application.OpenURL(new Uri(Folder).AbsoluteUri);
            }
        }
    }
}
