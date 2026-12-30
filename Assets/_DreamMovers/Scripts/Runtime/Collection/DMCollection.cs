using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// This player's own cosmetics: what they have, what they counted toward challenges. Kept in a file of its own beside the
    /// settings, so it goes along into any friend's room and a new run does not touch it.
    /// </summary>
    public static class DMCollection
    {
        static DMCollectionSave save;
        static string loadedFrom;

        /// <summary>A new one came in.</summary>
        public static event Action<DMCosmetic, DMCosmeticWay> Gained;
        /// <summary>Anything the collection screen shows changed.</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            save = null;
            Gained = null;
            Changed = null;
        }

        static readonly string What = DMText.Key("장식품 도감");

        public static string FilePath => Path.ChangeExtension(DMSettings.FilePath, null) + "_collection.json";

        public static DMCollectionSave Save
        {
            get
            {
                string path = FilePath;
                if (save == null || loadedFrom != path)
                {
                    save = DMSafeFile.Load<DMCollectionSave>(path, What);
                    loadedFrom = path;
                }
                return save;
            }
        }

        static DMCosmeticDatabase All => DMCosmeticDatabase.Current;

        public static int Count => All.cosmetics.FindAll(Has).Count;

        public static bool Has(DMCosmetic cosmetic) => cosmetic != null && Save.owned.Contains(cosmetic.name);

        public static bool IsFresh(DMCosmetic cosmetic) => Save.fresh.Contains(cosmetic.name);

        /// <summary>False when they have it already.</summary>
        public static bool Add(DMCosmetic cosmetic, DMCosmeticWay way)
        {
            if (cosmetic == null || Has(cosmetic))
            {
                return false;
            }
            Save.owned.Add(cosmetic.name);
            Save.fresh.Add(cosmetic.name);
            Write();
            Gained?.Invoke(cosmetic, way);
            Changed?.Invoke();
            return true;
        }

        public static int FreshCount => Save.fresh.Count;

        /// <summary>The player has looked through the collection: nothing is marked as new any more.</summary>
        public static void MarkSeen()
        {
            if (Save.fresh.Count > 0)
            {
                Save.fresh.Clear();
                Write();
                Changed?.Invoke();
            }
        }

        /// <summary>A won dream: counts toward the challenges and records, and hands out what the challenges give.</summary>
        public static void Tally(IEnumerable<DMTally> done)
        {
            foreach (DMTally tally in done)
            {
                Save.Count(tally, 1);
            }
            Save.streak++;
            Save.longestStreak = Mathf.Max(Save.longestStreak, Save.streak);
            Write();
            GiveForChallenges();
            Changed?.Invoke();
        }

        /// <summary>As much as never before, whether this dream is counted already or not. The very first is no record.</summary>
        public static bool IsRecord(int antiques) => antiques > 0 && antiques >= Save.mostAntiques && Save.CountOf(DMTally.DreamsWon) > 1;

        /// <summary>So many antiques came home from one dream.</summary>
        public static void KeepMost(int antiques)
        {
            if (antiques > Save.mostAntiques)
            {
                Save.mostAntiques = antiques;
                Keep();
            }
        }

        /// <summary>A toy went into the workshop's basket from this far (m).</summary>
        public static void KeepToss(float meters)
        {
            if (meters > Save.furthestToss)
            {
                Save.furthestToss = meters;
                Keep();
            }
        }

        /// <summary>A lost dream ends the streak.</summary>
        public static void EndStreak()
        {
            if (Save.streak > 0)
            {
                Save.streak = 0;
                Write();
                Changed?.Invoke();
            }
        }

        /// <summary>Also for challenges that were added to the game, or made easier, after they were met.</summary>
        public static void GiveForChallenges()
        {
            foreach (DMCosmetic cosmetic in All.cosmetics)
            {
                if (cosmetic != null && cosmetic.challenge != null && cosmetic.challenge.IsMet(Save))
                {
                    Add(cosmetic, DMCosmeticWay.Challenge);
                }
            }
        }

        /// <summary>Writes down what was changed in <see cref="Save"/> from outside.</summary>
        public static void Keep()
        {
            Write();
            Changed?.Invoke();
        }

        static void Write() => DMSafeFile.Write(FilePath, Save, What);

        // ---- Wearing ----

        public static bool IsWorn(DMCosmetic cosmetic)
        {
            int slot = All.slots.IndexOf(cosmetic.slot);
            return slot >= 0 && All.Worn(DMMyLook.Worn.extras, slot) == cosmetic;
        }

        /// <summary>Puts it on in place of what is in its slot, or takes it off. False when the doll cannot change now.</summary>
        public static bool ToggleWorn(DMCosmetic cosmetic)
        {
            int slot = All.slots.IndexOf(cosmetic.slot);
            if (slot < 0 || !Has(cosmetic) || !DMMyLook.CanChange)
            {
                return false;
            }
            DMLook look = DMMyLook.Worn;
            look.extras = look.extras.With(slot, IsWorn(cosmetic) ? (byte)0 : All.IdOf(cosmetic));
            DMMyLook.Wear(look);
            return true;
        }

        /// <summary>The clothes, color and hat stay on.</summary>
        public static void TakeAllOff()
        {
            DMLook look = DMMyLook.Worn;
            look.extras = default;
            DMMyLook.Wear(look);
        }

        /// <summary>The same without what this player does not have (the file is gone, or the game lost it).</summary>
        public static DMWornCosmetics OnlyOwned(DMWornCosmetics worn)
        {
            for (int slot = 0; slot < DMWornCosmetics.MostSlots; slot++)
            {
                if (worn[slot] != 0 && !Has(All.Worn(worn, slot)))
                {
                    worn = worn.With(slot, 0);
                }
            }
            return worn;
        }
    }
}
