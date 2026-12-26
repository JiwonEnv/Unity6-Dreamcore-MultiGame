using UnityEngine;

namespace DreamMovers
{
    [CreateAssetMenu(menuName = "Dream Movers/Workshop/Condition: Equipment (필요한 장비)", fileName = "DMCondition_Equipment")]
    public class DMEquipmentCondition : DMQuestCondition
    {
        [SerializeField] DMEquipmentData equipment;
        [SerializeField, Min(1)] int count = 1;

        public override bool IsMet(IDMQuestContext context) => equipment == null || context.CountOf(equipment) >= count;
        public override string Describe(IDMQuestContext context) => equipment == null ? DMText.Of("장비 없음")
            : DMText.With($"{equipment.displayName} {count}개 (지금 {context.CountOf(equipment)}개)");
    }
}
