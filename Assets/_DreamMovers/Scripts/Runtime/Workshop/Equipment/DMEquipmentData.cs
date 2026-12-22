using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// One piece of equipment as the workshop's shelf sells it. The asset's name is its key in the save file: do not rename
    /// it later.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Workshop/Equipment (장비)", fileName = "DMEquipment_New")]
    public class DMEquipmentData : ScriptableObject
    {
        [Tooltip("화면에 나오는 이름.")]
        public string displayName = "장비";
        [TextArea] public string description = "";
        [Tooltip("끄면 선반에 나오지 않는다. 이미 산 것은 남는다.")]
        public bool forSale = true;
        [Min(0)] public int price = 500;
        [Tooltip("공방에 함께 둘 수 있는 개수.")]
        [Range(1, 20)] public int most = 4;
        [Tooltip("살 수 있는 조건 (모두 채워야 한다). 의뢰와 같은 조건 에셋을 넣는다.")]
        public List<DMQuestCondition> conditions = new List<DMQuestCondition>();
    }
}
