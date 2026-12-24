using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Every cosmetic of the game (Assets/_DreamMovers/Resources/DMCosmetics.asset). What a doll wears is saved and sent as
    /// places in these lists, so add new ones at the end.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Collection/Database (장식품 목록)", fileName = "DMCosmetics")]
    public class DMCosmeticDatabase : ScriptableObject
    {
        public const string ResourceName = "DMCosmetics";
        /// <summary>Numbers are sent as a byte, and 0 is nothing.</summary>
        public const int Most = byte.MaxValue;

        [Tooltip("인형에 장식이 붙는 자리. 도감의 탭이 된다. 8개까지. 새 자리는 맨 아래에.")]
        public List<DMCosmeticSlot> slots = new List<DMCosmeticSlot>();
        [Tooltip("모든 장식품. 도감에 이 순서로 나온다. 새 것은 맨 아래에 더하고, 순서를 바꾸거나 지우지 않는다.")]
        public List<DMCosmetic> cosmetics = new List<DMCosmetic>();

        [Header("한꺼번에 나오는 수")]
        [Tooltip("꿈 하나에 떨어져 있는 꾸러미는 많아야 이만큼.")]
        [Range(0, 5)] public int mostInDream = 1;
        [Tooltip("골동품상이 한 번에 가져오는 장식품은 많아야 이만큼.")]
        [Range(0, 5)] public int mostAtTrader = 2;

        static DMCosmeticDatabase current;

        public static DMCosmeticDatabase Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<DMCosmeticDatabase>(ResourceName);
                    if (current == null)
                    {
                        Debug.LogError($"[DreamMovers] Resources/{ResourceName} is missing: there is nothing to collect");
                        current = CreateInstance<DMCosmeticDatabase>();
                    }
                }
                return current;
            }
        }

        /// <summary>The number it is sent as, 0 when it is not in the list.</summary>
        public byte IdOf(DMCosmetic cosmetic) => cosmetic != null ? (byte)(cosmetics.IndexOf(cosmetic) + 1) : (byte)0;

        /// <summary>Null for nothing, and for one this game does not have.</summary>
        public DMCosmetic Find(int id) => id > 0 && id <= cosmetics.Count ? cosmetics[id - 1] : null;

        /// <summary>By its file name, as collections remember it. Null when it is gone from the game.</summary>
        public DMCosmetic Find(string key) => cosmetics.Find(cosmetic => cosmetic != null && cosmetic.name == key);

        /// <summary>What is worn in that slot, or null.</summary>
        public DMCosmetic Worn(DMWornCosmetics worn, int slot)
        {
            DMCosmetic cosmetic = Find(worn[slot]);
            return cosmetic != null && slot < slots.Count && cosmetic.slot == slots[slot] ? cosmetic : null;
        }
    }
}
