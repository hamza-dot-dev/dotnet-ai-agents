namespace NetAgents.Infrastructure.AI.Providers;

/// <summary>
/// Infrastructure-owned copy of the appsettings AI section.
/// </summary>
public sealed class AIOptions
{
    /// <summary>
    /// Provider key used to select the agent provider.
    /// </summary>
    public string Provider { get; init; } = "Ollama";

    /// <summary>
    /// Chat model or deployment name for the selected provider.
    /// </summary>
    public string ChatModel { get; init; } = "llama3.2";

    /// <summary>
    /// Embedding model or deployment name for the selected provider.
    /// </summary>
    public string EmbeddingModel { get; init; } = "nomic-embed-text";

    /// <summary>
    /// Provider endpoint, such as the local Ollama URL or an Azure OpenAI resource URL.
    /// </summary>
    public string Endpoint { get; init; } = "http://localhost:11434";

    /// <summary>
    /// Provider API key when the selected provider requires one.
    /// </summary>
    public string ApiKey { get; init; } = string.Empty;
}
