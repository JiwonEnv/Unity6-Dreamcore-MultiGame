using UnityEngine;

namespace DreamMovers
{
    [CreateAssetMenu(menuName = "Dream Movers/Workshop/Condition: Reputation (평판)", fileName = "DMCondition_Reputation")]
    public class DMReputationCondition : DMQuestCondition
    {
        [SerializeField, Min(0)] int reputation = 20;

        public override bool IsMet(IDMQuestContext context) => context.Reputation >= reputation;
        public override string Describe(IDMQuestContext context) => DMText.With($"평판 {reputation} 이상 (지금 {context.Reputation})");
    }
}
