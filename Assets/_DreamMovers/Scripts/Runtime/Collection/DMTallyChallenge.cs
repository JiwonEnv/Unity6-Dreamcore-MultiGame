using UnityEngine;

namespace DreamMovers
{
    [CreateAssetMenu(menuName = "Dream Movers/Collection/Challenge: Count (도전: 몇 번 하기)", fileName = "DMChallenge_New")]
    public class DMTallyChallenge : DMChallenge
    {
        [Tooltip("무엇을 세는지: 꿈 성공, 하나도 안 깨고 성공, 아무도 안 잡히고 성공, 운반 · 청소 · 정화 · 퇴치 할 일을 마친 횟수.")]
        public DMTally tally;
        [Min(1)] public int needed = 3;

        public override int Needed => needed;
        public override int Progress(DMCollectionSave save) => save.CountOf(tally);

        public override string Description
        {
            get
            {
                switch (tally)
                {
                    case DMTally.DreamsWon: return DMText.With($"꿈 {needed}번 성공하기");
                    case DMTally.DreamsUnbroken: return DMText.With($"아무것도 깨지 않고 {needed}번 성공하기");
                    case DMTally.DreamsUncaught: return DMText.With($"아무도 잡히지 않고 {needed}번 성공하기");
                    case DMTally.CarryTasks: return DMText.With($"운반 할 일 {needed}번 마치기");
                    case DMTally.CleanTasks: return DMText.With($"청소 할 일 {needed}번 마치기");
                    case DMTally.PurifyTasks: return DMText.With($"정화 할 일 {needed}번 마치기");
                    case DMTally.DefeatTasks: return DMText.With($"퇴치 할 일 {needed}번 마치기");
                    default: return $"{tally} {needed}";
                }
            }
        }
    }
}
