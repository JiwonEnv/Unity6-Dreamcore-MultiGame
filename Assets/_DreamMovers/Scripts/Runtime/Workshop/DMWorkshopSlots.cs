using System;
using System.IO;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The workshops a player can keep side by side, one file each: one with friends, one alone. Which one is open is a
    /// setting and changes only in the menu; what is in a file is the business of <see cref="DMWorkshopSaveFile"/>.
    /// </summary>
    public static class DMWorkshopSlots
    {
        public const int Count = 3;

        /// <summary>The one that is played, from 0.</summary>
        public static int Current => Mathf.Clamp(DMSettings.Current.workshopSlot, 0, Count - 1);

        /// <summary>The first keeps the name from when there was only one.</summary>
        public static string PathOf(int slot) =>
            Path.ChangeExtension(DMSettings.FilePath, null) + (slot == 0 ? "_workshop.json" : $"_workshop_{slot + 1}.json");

        public static void Choose(int slot)
        {
            if (slot != Current)
            {
                DMSettings.Current.workshopSlot = slot;
                DMSettings.Current.Save();
            }
        }

        /// <summary>What is in it, only looking; null when nobody has begun one there.</summary>
        public static DMWorkshopSave Look(int slot) => DMSafeFile.Peek(PathOf(slot), out DMWorkshopSave save) && save.started ? save : null;

        public static DateTime LastPlayed(int slot) => File.GetLastWriteTime(PathOf(slot));

        /// <summary>With none begun there is nothing to choose between.</summary>
        public static bool AnyStarted
        {
            get
            {
                for (int slot = 0; slot < Count; slot++)
                {
                    if (Look(slot) != null)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        /// <summary>Empty again. The file itself is kept under another name.</summary>
        public static void Clear(int slot) => DMSafeFile.PutAway(PathOf(slot));
    }
}
