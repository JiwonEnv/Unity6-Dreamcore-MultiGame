namespace DreamMovers
{
    /// <summary>Put beside a <see cref="DMInteractable"/> to say what the key does right now.</summary>
    public interface IDMPromptSource
    {
        string Prompt { get; }
    }
}
