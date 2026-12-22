using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A quest on the workshop's board: how its dream differs from the scene's own numbers, what it pays, what it asks for.
    /// The asset's name is its key in the save file.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Workshop/Quest (의뢰)", fileName = "DMQuest_New")]
    public class DMQuestData : ScriptableObject
    {
        [Header("게시판에 보이는 것")]
        public string displayName = "의뢰";
        [TextArea] public string description = "";
        [Tooltip("별 개수로 보이는 어려움.")]
        [Range(1, 5)] public int difficulty = 1;

        [Header("꿈")]
        [Tooltip("꿈이 깨기까지의 시간(초).")]
        [Min(10f)] public float roundSeconds = 720f;
        [Tooltip("할 일과 목표량.")]
        public DMObjectiveSet objectives = new DMObjectiveSet();
        [Tooltip("이 의뢰에서 나오는 골동품. 비우면 꿈 씬의 목록.")]
        public DMValuableSet valuables;
        public bool butler = true;
        public bool bellHorse = true;
        [Tooltip("청소가 할 일에 있을 때 놓는 얼룩 장부 프리팹.")]
        public NetworkObject stainField;
        [Tooltip("시작 지점 옆에 놓는 도구 프리팹 (대걸레, 양동이).")]
        public List<NetworkObject> startProps = new List<NetworkObject>();

        [Header("보수")]
        [Tooltip("성공하면 회수품과 별도로 바로 받는 재화.")]
        [Min(0)] public int reward = 500;
        [Min(0)] public int reputationOnSuccess = 10;
        [Min(0)] public int reputationLossOnFailure = 4;

        [Header("조건 (모두 채워야 출발)")]
        public List<DMQuestCondition> conditions = new List<DMQuestCondition>();

        public bool IsOpenTo(IDMQuestContext context)
        {
            foreach (DMQuestCondition condition in conditions)
            {
                if (condition != null && !condition.IsMet(context))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
