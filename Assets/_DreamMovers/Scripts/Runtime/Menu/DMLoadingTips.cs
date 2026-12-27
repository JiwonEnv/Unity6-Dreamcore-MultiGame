using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// What the loading screen tells the player, one line at a time and none twice in a row: how the game goes, and what
    /// helps against the monsters (<see cref="DMCaughtWords"/>, the same words as when somebody is caught).
    /// </summary>
    public class DMLoadingTips
    {
        static readonly string[] HowTo =
        {
            DMText.Of("무거운 골동품은 둘이 같이 잡아야 들린다"),
            DMText.Of("할 일을 다 하면 오르골이 열린다. 모두 모여야 꿈에서 나간다"),
            DMText.Of("잡힌 친구는 솜뭉치가 된다. 오르골에 놓으면 다시 일어난다"),
            DMText.Of("잡혀서 기다리는 동안 친구의 화면을 넘겨 볼 수 있다"),
            DMText.Of("혼자 들어간 꿈에서는 잡혀도 스스로 다시 일어날 때가 있다. 믿지는 말자"),
            DMText.Of("현관 홀에는 몬스터가 들어오지 못한다"),
            DMText.Of("잡은 물건은 돌려서 좁은 곳을 지날 수 있다"),
            DMText.Of("할 일에 있는 물건은 깨지지 않는다. 다른 골동품은 조심히 옮기자"),
            DMText.Of("말하지 않아도 가리킬 수 있다. 가리키면 친구 모두에게 표시가 보인다"),
            DMText.Of("버릇 있는 골동품은 까다로운 만큼 비싸다"),
            DMText.Of("특별 부탁은 지키면 더 받는다. 놓쳐도 잃는 것은 없다"),
            DMText.Of("시계 서재의 시계가 울리는 동안에는 소리가 묻힌다. 무거운 물건은 그때 옮기자"),
            DMText.Of("작은 물건과 도구는 주머니에 넣을 수 있다"),
            DMText.Of("골동품은 어울리는 방에 있을 때가 많다. 회중시계는 시계 서재부터 찾아보자"),
            DMText.Of("솜에 눌린 듯한 목소리는 친구가 아닐 수도 있다"),
            DMText.Of("같은 수법만 되풀이하면 몬스터가 배운다. 방법을 바꿔 보자"),
            DMText.Of("던지기는 공방의 실뭉치와 바구니로 연습할 수 있다"),
        };

        static readonly DMCaughtWhy[] AboutMonsters =
        {
            DMCaughtWhy.TooClose, DMCaughtWhy.Seen, DMCaughtWhy.SeenRunning, DMCaughtWhy.SeenCarrying, DMCaughtWhy.SeenInLight,
            DMCaughtWhy.SeenHiding, DMCaughtWhy.HeardSteps, DMCaughtWhy.HeardBump, DMCaughtWhy.HeardBreak, DMCaughtWhy.HeardBell,
        };

        readonly List<string> waiting = new List<string>();

        public string Current { get; private set; } = string.Empty;

        public static List<string> All()
        {
            var all = new List<string>(HowTo);
            foreach (DMCaughtWhy why in AboutMonsters)
            {
                all.Add(DMCaughtWords.Tip(why));
            }
            return all;
        }

        /// <summary>Another one by chance; all of them come up before one comes again.</summary>
        public void Next()
        {
            if (waiting.Count == 0)
            {
                waiting.AddRange(All());
                waiting.Remove(Current);
            }
            int picked = Random.Range(0, waiting.Count);
            Current = waiting[picked];
            waiting.RemoveAt(picked);
        }
    }
}
