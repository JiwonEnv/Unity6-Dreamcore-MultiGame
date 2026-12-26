using System;
using System.IO;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// This player's notebook: which monsters they met and how it went. In a file of its own beside the settings, like the
    /// cosmetics (<see cref="DMCollection"/>), so it goes along into any friend's room. <see cref="DMMonsterSighting"/> writes in it.
    /// </summary>
    public static class DMMonsterBook
    {
        static readonly string What = DMText.Key("몬스터 수첩");

        static DMMonsterBookSave save;
        static string loadedFrom;

        public static event Action Changed;
        /// <summary>The page that was opened last by meeting its monster, since the game was started.</summary>
        public static DMMonsterPage LatestMet { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            save = null;
            Changed = null;
            LatestMet = null;
        }

        public static string FilePath => Path.ChangeExtension(DMSettings.FilePath, null) + "_monsters.json";

        public static DMMonsterBookSave Save
        {
            get
            {
                string path = FilePath;
                if (save == null || loadedFrom != path)
                {
                    save = DMSafeFile.Load<DMMonsterBookSave>(path, What);
                    loadedFrom = path;
                }
                return save;
            }
        }

        /// <summary>Null when they have not met it.</summary>
        public static DMMonsterRecord Of(DMMonsterPage page) => page == null ? null : Save.records.Find(record => record.page == page.name);

        public static int MetCount => DMMonsterPages.Current.pages.FindAll(page => Of(page) != null).Count;
        public static int FreshCount => DMMonsterPages.Current.pages.FindAll(page => Of(page) is { fresh: true }).Count;

        /// <summary>Nothing happens when they know it already, or it has no page.</summary>
        public static void Meet(DMMonsterPage page)
        {
            if (page != null && Of(page) == null)
            {
                Know(page);
                Write();
            }
        }

        public static void CaughtBy(DMMonsterPage page, DMCaughtWhy why)
        {
            if (page == null)
            {
                return;
            }
            DMMonsterRecord record = Know(page);
            record.caught++;
            if (why != DMCaughtWhy.Unknown && !record.reasons.Contains(why))
            {
                record.reasons.Add(why);
            }
            Write();
        }

        public static void DroveOff(DMMonsterPage page)
        {
            if (page != null)
            {
                Know(page).drivenOff++;
                Write();
            }
        }

        /// <summary>Its page has been read.</summary>
        public static void MarkSeen(DMMonsterPage page)
        {
            if (Of(page) is { fresh: true } record)
            {
                record.fresh = false;
                Write();
            }
        }

        static DMMonsterRecord Know(DMMonsterPage page)
        {
            DMMonsterRecord record = Of(page);
            if (record == null)
            {
                record = new DMMonsterRecord { page = page.name };
                Save.records.Add(record);
                LatestMet = page;
            }
            return record;
        }

        static void Write()
        {
            DMSafeFile.Write(FilePath, Save, What);
            Changed?.Invoke();
        }
    }
}
