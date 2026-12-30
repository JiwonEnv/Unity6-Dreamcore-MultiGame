using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A place a quest can lead to (<see cref="DMQuestData.map"/>): a scene with a <see cref="DMDreamGround"/> in it. Another house
    /// from the generator, rooms built by hand and open country are all the same to the quest.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Dream Map (꿈의 맵)", fileName = "DMDreamMap_New")]
    public class DMDreamMap : ScriptableObject
    {
        [Tooltip("씬 파일 이름(확장자 없이). 빌드 설정의 씬 목록에도 있어야 한다.")]
        public string scene = "";
    }
}
