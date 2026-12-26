using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Every title there is, the ones that matter most first.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Titles/Title Set (이름 목록)", fileName = "DMTitleSet_New")]
    public class DMTitleSet : ScriptableObject
    {
        [Tooltip("위에 있는 것부터 나눠 준다. 한 사람은 하나만 받으니, 꼭 보여 주고 싶은 것을 위에 둔다. '없음' 이름은 네 개 이상 두면 겹치지 않는다.")]
        public List<DMTitle> titles = new List<DMTitle>();
    }
}
