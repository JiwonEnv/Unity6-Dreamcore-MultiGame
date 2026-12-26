using UnityEngine;

namespace DreamMovers
{
    [CreateAssetMenu(menuName = "Dream Movers/Workshop/Condition: Players (인원 수)", fileName = "DMCondition_Players")]
    public class DMPlayerCountCondition : DMQuestCondition
    {
        [SerializeField, Range(1, 4)] int atLeast = 2;
        [SerializeField, Range(1, 4)] int atMost = 4;

        public override bool IsMet(IDMQuestContext context) => context.PlayerCount >= atLeast && context.PlayerCount <= atMost;

        public override string Describe(IDMQuestContext context)
        {
            string range = atMost >= DMSession.MaxRoomSize ? DMText.With($"{atLeast}명 이상") : atLeast == atMost ? DMText.With($"{atLeast}명만") : DMText.With($"{atLeast}~{atMost}명");
            return DMText.With($"{range} (지금 {context.PlayerCount}명)");
        }
    }
}
