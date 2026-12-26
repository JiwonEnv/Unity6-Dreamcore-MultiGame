using UnityEngine;

namespace DreamMovers
{
    /// <summary>One title of the result screen: its words, and what one has to have done the most of.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Titles/Title (결과 화면 이름)", fileName = "DMTitle_New")]
    public class DMTitle : ScriptableObject
    {
        [Tooltip("결과 화면에 나오는 이름. 짧게 (15자까지).")]
        public string displayName = "새 이름";
        [Tooltip("이름 아래의 작은 글. {0} 자리에 숫자가 들어간다. 비우면 나오지 않는다.")]
        public string note = "";
        [Tooltip("이것을 가장 많이 한 사람이 받는다. '없음'이면 아무 이름도 못 받은 사람에게 간다.")]
        public DMDeed deed;
        [Tooltip("적어도 이만큼은 해야 받는다.")]
        [Min(1)] public int least = 1;

        public string Note(int amount) => DMText.Of(note).Replace("{0}", amount.ToString("N0"));
    }
}
