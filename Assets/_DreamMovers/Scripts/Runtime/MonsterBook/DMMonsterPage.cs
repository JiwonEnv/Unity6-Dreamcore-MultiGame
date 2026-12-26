using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// One monster's page in the notebook of the workshop (<see cref="DMMonsterStand"/>). The asset's file name is what players' notebooks
    /// remember: do not rename it later.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Page (몬스터 수첩 한 쪽)", fileName = "DMMonsterPage_New")]
    public class DMMonsterPage : ScriptableObject
    {
        [Tooltip("이 몬스터의 프리팹. 이름과 사진은 여기에서 저절로 나온다.")]
        public DMMonster monster;
        [Tooltip("이름 아래의 한 줄. 어떤 몬스터인지.")]
        public string kind = "";
        [Tooltip("어떻게 알아채는지. 한 칸에 한 줄씩.")]
        [TextArea] public List<string> notices = new List<string>();
        [Tooltip("알아챈 다음 무엇을 하는지. 한 칸에 한 줄씩.")]
        [TextArea] public List<string> abilities = new List<string>();
        [Tooltip("플레이어가 어떻게 하면 되는지. 한 칸에 한 줄씩.")]
        [TextArea] public List<string> answers = new List<string>();

        public string Title => monster != null ? monster.DisplayName : name;

        /// <summary>This one is about that monster. A variant with a profile of its own but no page of its own counts by its name.</summary>
        public bool IsAbout(DMMonster other) => monster != null && (monster.Profile == other.Profile || Title == other.DisplayName);
    }
}
