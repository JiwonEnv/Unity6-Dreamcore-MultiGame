using UnityEngine;

namespace DreamMovers
{
    /// <summary>One place on the doll for a cosmetic (face, neck, back...): one thing is worn there at a time. A tab in the collection.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Collection/Slot (장식품 자리)", fileName = "DMCosmeticSlot_New")]
    public class DMCosmeticSlot : ScriptableObject
    {
        public string displayName = "머리";
    }
}
