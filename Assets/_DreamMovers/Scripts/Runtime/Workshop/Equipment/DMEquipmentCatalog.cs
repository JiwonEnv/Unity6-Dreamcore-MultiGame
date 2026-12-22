using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Everything the workshop's shelf can sell, in the order it is shown.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Workshop/Equipment Catalog (장비 목록)", fileName = "DMEquipmentCatalog_New")]
    public class DMEquipmentCatalog : ScriptableObject
    {
        public List<DMEquipmentData> items = new List<DMEquipmentData>();
    }
}
