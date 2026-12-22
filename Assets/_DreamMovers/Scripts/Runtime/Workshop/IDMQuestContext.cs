namespace DreamMovers
{
    /// <summary>What a quest's conditions can ask about.</summary>
    public interface IDMQuestContext
    {
        int Reputation { get; }
        int PlayerCount { get; }
        int LevelOf(DMFacilityData facility);
    }
}
