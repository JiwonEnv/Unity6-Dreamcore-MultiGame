using UnityEngine;

namespace DreamMovers
{
    [CreateAssetMenu(menuName = "Dream Movers/Workshop/Condition: Facility Level (시설 단계)", fileName = "DMCondition_Facility")]
    public class DMFacilityCondition : DMQuestCondition
    {
        [SerializeField] DMFacilityData facility;
        [SerializeField, Min(1)] int level = 1;

        public override bool IsMet(IDMQuestContext context) => facility == null || context.LevelOf(facility) >= level;
        public override string Describe(IDMQuestContext context) => facility == null ? DMText.Of("시설 없음")
            : DMText.With($"{facility.displayName} {level}단계 (지금 {context.LevelOf(facility)}단계)");
    }
}
