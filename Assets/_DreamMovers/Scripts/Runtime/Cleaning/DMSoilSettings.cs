using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>How fast one kind of cleaning tool gets dirty, and what gets it clean again (<see cref="DMSoils"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Cleaning/Soil Settings (도구 더러워짐)", fileName = "DMSoil_New")]
    public class DMSoilSettings : ScriptableObject
    {
        [Tooltip("한 번 헹구고 닦을 수 있는 얼룩 수. 다 쓰고 또 닦으면 얼룩이 번진다. 0이면 더러워지지 않는다."), Min(0)]
        public int stainsPerRinse = 3;
        [Tooltip("이 도구를 깨끗하게 하는 방법. 하나라도 맞는 곳이면 된다.")]
        public List<DMCleanMethod> cleanedBy = new List<DMCleanMethod>();
    }
}
