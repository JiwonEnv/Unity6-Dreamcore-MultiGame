namespace DreamMovers
{
    /// <summary>What the screens may tell about an antique's worth before the merchant has seen it (<see cref="DMWorthSettings"/>).</summary>
    public static class DMWorth
    {
        public static DMWorthSettings Settings => DMWorkshop.Instance != null ? DMWorkshop.Instance.Rules.worth : null;

        public static DMWorthShown InDream => Settings != null ? Settings.inDream : DMWorthShown.Hidden;
        public static bool ShowsNumbers => InDream == DMWorthShown.Number;

        /// <summary>For the antique's own card or tag; empty when nothing is told.</summary>
        public static string Of(DMValuable item)
        {
            switch (InDream)
            {
                case DMWorthShown.Number:
                    return item.CurrentValue.ToString("N0");
                case DMWorthShown.Grade:
                    DMWorthGrade grade = Settings.GradeOf(item.CurrentSpec.Value);
                    return grade != null ? DMText.Of(grade.looks) : string.Empty;
                default:
                    return string.Empty;
            }
        }

        /// <summary>For several at once: how many, or what they are worth together.</summary>
        public static string Of(int count, int value) => ShowsNumbers ? value.ToString("N0") : DMText.With($"{count}개");
    }
}
