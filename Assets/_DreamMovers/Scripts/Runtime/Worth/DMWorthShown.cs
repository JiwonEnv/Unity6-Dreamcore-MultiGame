namespace DreamMovers
{
    /// <summary>How much of an antique's worth a player sees in a dream. Saved in assets: never renumber.</summary>
    public enum DMWorthShown
    {
        [UnityEngine.InspectorName("숨김 (골동품상이 알려 준다)")] Hidden = 0,
        [UnityEngine.InspectorName("등급의 느낌만")] Grade = 1,
        [UnityEngine.InspectorName("숫자 그대로")] Number = 2,
    }
}
