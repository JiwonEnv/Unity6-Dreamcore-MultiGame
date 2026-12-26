using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The player's files as JSON: written whole or not at all, with the one before kept beside it. A file that cannot be
    /// read is set aside, never overwritten, and the one before takes its place. What went wrong is told once
    /// (<see cref="TakeNotice"/>).
    /// </summary>
    public static class DMSafeFile
    {
        /// <summary>Files that could neither be read nor moved: leave them alone and play without saving.</summary>
        static readonly HashSet<string> Untouchable = new HashSet<string>();
        /// <summary>Files whose failed writing was told: they are written often.</summary>
        static readonly HashSet<string> ToldFailed = new HashSet<string>();
        static readonly Queue<string> Notices = new Queue<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Untouchable.Clear();
            ToldFailed.Clear();
            Notices.Clear();
        }

        /// <summary>The one before, as it was when the file was last written.</summary>
        public static string PreviousOf(string path) => path + ".previous";

        /// <summary>Something to tell the player about their files, once each.</summary>
        public static bool TakeNotice(out string notice) => Notices.TryDequeue(out notice);

        /// <summary>A new one when there is no file, or none that can be read.</summary>
        /// <param name="what">What the player calls it.</param>
        public static T Load<T>(string path, string what) where T : DMSave, new()
        {
            if (!File.Exists(path))
            {
                return new T();
            }
            if (TryRead(path, out T save, out string why))
            {
                return save;
            }
            SetAside(path, what, why);
            string previous = PreviousOf(path);
            if (File.Exists(previous) && TryRead(previous, out save, out why))
            {
                Debug.LogWarning($"[DreamMovers] {what}: went on with the one before");
                Notices.Enqueue(DMText.Pack($"{what} 파일을 읽지 못해서 바로 전에 저장된 것으로 되돌렸습니다. 읽지 못한 파일은 지우지 않고 남겨 두었습니다."));
                return save;
            }
            Notices.Enqueue(DMText.Pack($"{what} 파일을 읽지 못해서 새로 시작합니다. 읽지 못한 파일은 지우지 않고 남겨 두었습니다."));
            return new T();
        }

        /// <summary>Only looking: nothing is moved or told. The one before counts when the file cannot be read, as in <see cref="Load"/>.</summary>
        public static bool Peek<T>(string path, out T save) where T : DMSave
        {
            save = null;
            return File.Exists(path) && (TryRead(path, out save, out _) || (File.Exists(PreviousOf(path)) && TryRead(PreviousOf(path), out save, out _)));
        }

        /// <summary>The player does not want it any more: out of the way, under a name the game does not read.</summary>
        public static void PutAway(string path)
        {
            if (File.Exists(path))
            {
                SetAside(path, path, "the player emptied it");
            }
        }

        static bool TryRead<T>(string path, out T save, out string why) where T : DMSave
        {
            save = null;
            try
            {
                save = JsonUtility.FromJson<T>(File.ReadAllText(path));
                why = save == null ? "it is empty" : save.TryUpgrade() ? null : $"version {save.version} is not known here";
            }
            catch (Exception e)
            {
                why = e.Message;
            }
            return why == null;
        }

        public static void Write(string path, DMSave save, string what)
        {
            if (Untouchable.Contains(path))
            {
                return;
            }
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string fresh = path + ".new";
                WriteThrough(fresh, JsonUtility.ToJson(save, true));
                if (File.Exists(path))
                {
                    File.Replace(fresh, path, PreviousOf(path));
                }
                else
                {
                    File.Move(fresh, path);
                }
                ToldFailed.Remove(path);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[DreamMovers] {what} could not be saved: {e.Message}");
                if (ToldFailed.Add(path))
                {
                    Notices.Enqueue(DMText.Pack($"{what} 파일을 저장하지 못했습니다. 디스크에 빈 자리가 있는지 확인해 주세요."));
                }
            }
        }

        /// <summary>Really on the disk before it takes the old one's place, also when the power goes out.</summary>
        static void WriteThrough(string path, string text)
        {
            using var stream = new FileStream(path, FileMode.Create, FileAccess.Write);
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            stream.Write(bytes, 0, bytes.Length);
            stream.Flush(true);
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
