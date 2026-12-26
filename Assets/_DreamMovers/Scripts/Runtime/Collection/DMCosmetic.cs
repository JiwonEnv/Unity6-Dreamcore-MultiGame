using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Something for the doll to wear that has to be found, bought or earned first. It can be had in any mix of the three
    /// ways. The asset's file name is what players' collections remember: do not rename it later.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Collection/Cosmetic (장식품)", fileName = "DMCosmetic_New")]
    public class DMCosmetic : ScriptableObject
    {
        public string displayName = "새 장식품";
        public DMCosmeticSlot slot;
        [Tooltip("임시 모양. 옷장의 옷과 같은 방식: 머리나 몸통에 붙는 도형들.")]
        public List<DMLookPiece> shapes = new List<DMLookPiece>();

        [Header("얻는 방법 (여러 개를 켜도 된다)")]
        public DMDreamFind dream = new DMDreamFind();
        public DMTraderGoods trader = new DMTraderGoods();
        [Tooltip("이 도전을 해내면 얻는다. 비워 두면 도전으로는 못 얻는다.")]
        public DMChallenge challenge;

        public bool CanBeHad => (dream.on && dream.chance > 0f) || (trader.on && trader.chance > 0f) || challenge != null;

        /// <summary>For someone who does not have it yet: where to look, one line per way.</summary>
        public string Hint()
        {
            var ways = new List<string>();
            if (dream.on)
            {
                string where = string.Join(", ", dream.quests.ConvertAll(quest => quest != null ? DMText.Of(quest.displayName) : "?"));
                ways.Add(where.Length == 0 ? DMText.Of("꿈속 꾸러미") : DMText.With($"꿈속 꾸러미: {where}"));
            }
            if (trader.on)
            {
                ways.Add(DMText.Of("골동품상이 가끔 판다"));
            }
            if (challenge != null)
            {
                ways.Add(DMText.With($"도전: {challenge.Description}"));
            }
            return string.Join("\n", ways);
        }
    }
}
