using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>What this player has done over all runs (<see cref="DMCollection"/>), as a card of the ledger.</summary>
    public static class DMRecordsCard
    {
        public static DMStationCard Make()
        {
            DMCollectionSave save = DMCollection.Save;
            var notes = new List<string>
            {
                DMText.With($"성공한 꿈 {save.CountOf(DMTally.DreamsWon)}번 · 이어서 성공 최고 {save.longestStreak}번"),
                DMText.With($"한 꿈에서 가장 많이 가져온 값 {save.mostBrought:N0}"),
                DMText.With($"아무것도 안 깨뜨린 꿈 {save.CountOf(DMTally.DreamsUnbroken)}번"),
                DMText.With($"아무도 안 잡힌 꿈 {save.CountOf(DMTally.DreamsUncaught)}번"),
                DMText.With($"지킨 특별 부탁 {save.CountOf(DMTally.FavorsKept)}번"),
                DMText.With($"마친 할 일: 나르기 {save.CountOf(DMTally.CarryTasks)} · 청소 {save.CountOf(DMTally.CleanTasks)}"),
                DMText.With($"정화 {save.CountOf(DMTally.PurifyTasks)} · 퇴치 {save.CountOf(DMTally.DefeatTasks)}")
            };
            if (save.furthestToss > 0f)
            {
                notes.Add(DMText.With($"공방 바구니에 가장 멀리 넣은 거리 {save.furthestToss:0.0} m"));
            }
            return new DMStationCard
            {
                Title = DMText.Of("내 기록"),
                Detail = DMText.Of("이 PC에서 지금까지 한 일. 공방을 새로 시작해도 남는다."),
                Notes = notes.ToArray()
            };
        }
    }
}
