using System;
using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>What this player has done over all runs (<see cref="DMCollection"/>), as a card of the ledger: one record a line, its number at the end.</summary>
    public static class DMRecordsCard
    {
        public static DMStationCard Make()
        {
            DMCollectionSave save = DMCollection.Save;
            var lines = new List<DMStationLine>
            {
                Line(DMText.Of("성공한 꿈"), save.CountOf(DMTally.DreamsWon).ToString("N0")),
                Line(DMText.Of("이어서 성공"), save.longestStreak.ToString("N0")),
                Line(DMText.Of("한 꿈에 가장 많이"), DMText.With($"{save.mostAntiques}개")),
                Line(DMText.Of("안 깨뜨린 꿈"), save.CountOf(DMTally.DreamsUnbroken).ToString("N0")),
                Line(DMText.Of("안 잡힌 꿈"), save.CountOf(DMTally.DreamsUncaught).ToString("N0")),
                Line(DMText.Of("지킨 부탁"), save.CountOf(DMTally.FavorsKept).ToString("N0")),
                Line(DMText.Of("나르기 · 청소"), $"{save.CountOf(DMTally.CarryTasks):N0} · {save.CountOf(DMTally.CleanTasks):N0}"),
                Line(DMText.Of("정화 · 퇴치"), $"{save.CountOf(DMTally.PurifyTasks):N0} · {save.CountOf(DMTally.DefeatTasks):N0}")
            };
            if (save.furthestToss > 0f)
            {
                lines.Add(Line(DMText.Of("바구니 던지기"), $"{save.furthestToss:0.0} m"));
            }
            return new DMStationCard
            {
                Title = DMText.Of("내 기록"),
                Detail = DMText.Of("공방을 새로 시작해도 남는다."),
                Lines = lines.ToArray(),
                Notes = Array.Empty<string>()
            };
        }

        static DMStationLine Line(string text, string value) => new DMStationLine(text, value, true);
    }
}
