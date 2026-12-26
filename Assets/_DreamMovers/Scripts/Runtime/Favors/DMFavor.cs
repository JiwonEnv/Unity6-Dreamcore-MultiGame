using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A special request on top of a quest: who keeps it is paid more, who does not loses nothing. Which quest has which:
    /// <see cref="DMFavorSet"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Favors/Special Request (특별 부탁)", fileName = "DMFavor_New")]
    public class DMFavor : ScriptableObject
    {
        [Tooltip("무엇을 부탁하는지 짧게. {0} 자리에 아래 개수가 들어간다. 의뢰 게시판과 꿈속 할 일 아래에 나온다.")]
        public string displayName = "";
        [Tooltip("NothingBroken 아무것도 안 깨뜨리기 / NobodyCaught 아무도 안 잡히기 / NobodyChased 쫓기지 않기 / ExtraAntiques 할 일에 없는 골동품 더 가져오기.")]
        public DMFavorRule rule;
        [Tooltip("몇 개. ExtraAntiques에서만 쓴다.")]
        [Min(1)] public int amount = 1;

        [Header("뽑기와 보수")]
        [Tooltip("다른 부탁에 견주어 얼마나 자주 나오는지.")]
        [Min(0f)] public float weight = 1f;
        [Tooltip("지키면 의뢰 보수에 더 얹어 주는 비율(%).")]
        [Range(0, 200)] public int extraReward = 20;

        public string Title => DMText.Of(displayName).Replace("{0}", amount.ToString());
        /// <summary>Something to bring about; the others only have to be kept until the end.</summary>
        public bool IsGoal => rule == DMFavorRule.ExtraAntiques;

        /// <summary>What it adds to a quest that pays this much.</summary>
        public int RewardOn(int questReward) => Mathf.RoundToInt(questReward * extraReward / 1000f) * 10;
    }
}
