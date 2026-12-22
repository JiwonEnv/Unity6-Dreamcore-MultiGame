namespace DreamMovers
{
    /// <summary>What conditions (of a quest, or of a piece of equipment) can ask about.</summary>
    public interface IDMQuestContext
    {
        int Reputation { get; }
        int PlayerCount { get; }
        int LevelOf(DMFacilityData facility);
        /// <summary>How many of it the workshop has.</summary>
        int CountOf(DMEquipmentData equipment);
    }
}
