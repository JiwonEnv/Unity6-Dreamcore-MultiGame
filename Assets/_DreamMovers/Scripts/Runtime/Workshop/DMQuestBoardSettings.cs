using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Every quest that can turn up, and how many hang on the board at once.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Workshop/Quest Board (의뢰 게시판)", fileName = "DMQuestBoard_New")]
    public class DMQuestBoardSettings : ScriptableObject
    {
        [SerializeField] List<DMQuestData> quests = new List<DMQuestData>();
        [SerializeField, Range(1, 5)] int fewest = 2;
        [SerializeField, Range(1, 5)] int most = 3;

        public IReadOnlyList<DMQuestData> Quests => quests;

        public DMQuestData Find(string key) => quests.Find(q => q != null && q.name == key);

        /// <summary>
        /// Pins new quests, no two alike. One the players can take right now always comes first, so the board never blocks
        /// them; the others may still be locked, to show what there is to work toward.
        /// </summary>
        public void Roll(IDMQuestContext context, System.Random random, List<DMSavedOffer> offers)
        {
            offers.Clear();
            List<DMQuestData> pool = quests.FindAll(q => q != null);
            int count = Mathf.Min(pool.Count, random.Next(Mathf.Min(fewest, most), Mathf.Max(fewest, most) + 1));
            List<DMQuestData> open = pool.FindAll(q => q.IsOpenTo(context));
            if (open.Count > 0 && count > 0)
            {
                Pin(open[random.Next(open.Count)]);
            }
            else
            {
                Debug.LogWarning($"[DreamMovers] {name}: no quest without unmet conditions, the players may be stuck");
            }
            while (offers.Count < count)
            {
                Pin(pool[random.Next(pool.Count)]);
            }

            void Pin(DMQuestData quest)
            {
                pool.Remove(quest);
                offers.Add(new DMSavedOffer { quest = quest.name, seed = random.Next(1, int.MaxValue) });
            }
        }
    }
}
