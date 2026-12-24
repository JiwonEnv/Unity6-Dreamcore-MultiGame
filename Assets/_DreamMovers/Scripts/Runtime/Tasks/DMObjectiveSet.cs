using System;
using System.Collections.Generic;
using System.Linq;
using ProcLevelGen;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// What one dream may ask for. Each kind has its own field so its settings show plainly in the inspector; which kinds
    /// come up, and how much of each, is drawn from the quest's seed. The board shows the draw before leaving and the
    /// server draws the same one again in the dream. Everything drawn has to be done before the way out opens.
    /// </summary>
    [Serializable]
    public class DMObjectiveSet
    {
        [Tooltip("할 일 종류를 몇 가지 뽑나 (최소, 최대). 뽑을 수 있는 종류가 모자라면 있는 만큼만.")]
        [SerializeField] Vector2Int kindCount = new Vector2Int(2, 4);
        [Tooltip("운반: 정해진 물건을 오르골에 놓기.")]
        [SerializeField] DMCarryObjective carry = new DMCarryObjective();
        [Tooltip("청소: 얼룩 지우기.")]
        [SerializeField] DMCleanObjective clean = new DMCleanObjective();
        [Tooltip("정화: 방법을 정하는 중이라 아직 나오지 않는다.")]
        [SerializeField] DMPurifyObjective purify = new DMPurifyObjective();
        [Tooltip("퇴치: 무기로 몬스터를 물리치기. 이 꿈에 나오는 몬스터보다 많이 시키지 않는다.")]
        [SerializeField] DMDefeatObjective defeat = new DMDefeatObjective();

        public int FewestKinds => kindCount.x;
        public DMDefeatObjective Defeat => defeat;

        IEnumerable<DMObjective> All
        {
            get
            {
                yield return carry;
                yield return clean;
                yield return purify;
                yield return defeat;
            }
        }

        /// <summary>The kinds that can come up in a dream with these antiques.</summary>
        public List<DMObjective> Choices(DMValuableSet antiques) => All.Where(kind => kind.CanBeDrawn(antiques)).ToList();

        /// <summary>The task list for this seed, in the order the HUD shows it.</summary>
        public List<DMDreamTask> Draw(int seed, DMValuableSet antiques)
        {
            var random = new PLGRandomStream(seed);
            List<DMObjective> choices = Choices(antiques);
            int count = Mathf.Min(random.RandRange(kindCount.x, kindCount.y), choices.Count);
            var drawn = new HashSet<DMObjective>(choices.Where(kind => kind.Always));
            while (drawn.Count < count)
            {
                List<DMObjective> left = choices.Where(kind => !drawn.Contains(kind)).ToList();
                int ticket = random.RandRange(1, left.Sum(kind => kind.Weight));
                drawn.Add(left.First(kind => (ticket -= kind.Weight) <= 0));
            }
            var lines = new List<DMDreamTask>();
            foreach (DMObjective kind in choices.Where(drawn.Contains))
            {
                kind.Draw(random, antiques, lines);
            }
            return lines;
        }
    }
}
