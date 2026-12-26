using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Something in the workshop that is repaired step by step. What a level opens is decided by whoever asks for it
    /// (quest conditions, the equipment shelf). The asset's name is its key in the save file: do not rename it later.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Workshop/Facility (공방 시설)", fileName = "DMFacility_New")]
    public class DMFacilityData : ScriptableObject
    {
        [Tooltip("화면에 나오는 이름.")]
        public string displayName = "시설";
        [TextArea] public string description = "";
        [Tooltip("갖추는 단계. 처음은 0단계(아무것도 없음)이고, 한 줄이 한 단계다.")]
        public List<DMFacilityLevel> levels = new List<DMFacilityLevel>();
    }
}
