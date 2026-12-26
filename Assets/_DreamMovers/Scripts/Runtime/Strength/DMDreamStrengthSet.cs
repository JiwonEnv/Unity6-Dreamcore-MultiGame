using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The strengths the host can choose from, weakest first.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Workshop/Dream Strength Set (꿈의 세기 목록)", fileName = "DMStrengthSet_New")]
    public class DMDreamStrengthSet : ScriptableObject
    {
        [Tooltip("약한 것부터. 하나만 두면 게시판에서 고르는 단추가 없어진다.")]
        public List<DMDreamStrength> strengths = new List<DMDreamStrength>();
        [Tooltip("고르지 않았을 때의 세기.")]
        public DMDreamStrength usual;

        public bool HasChoice => strengths.Count > 1;

        /// <summary>By the asset's name, as in the save file; the usual one when there is no such (any more).</summary>
        public int IndexOf(string name)
        {
            int index = strengths.FindIndex(s => s != null && s.name == name);
            return index >= 0 ? index : Mathf.Max(0, strengths.IndexOf(usual));
        }

        /// <summary>Null when the list does not go that far.</summary>
        public DMDreamStrength At(int index) => index >= 0 && index < strengths.Count ? strengths[index] : null;
    }
}
