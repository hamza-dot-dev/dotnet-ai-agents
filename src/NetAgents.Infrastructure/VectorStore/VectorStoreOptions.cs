namespace NetAgents.Infrastructure.VectorStore;

/// <summary>
/// Infrastructure-owned copy of the appsettings VectorStore section.
/// </summary>
public sealed class VectorStoreOptions
{
    /// <summary>
    /// Vector store provider key, such as Qdrant or InMemory.
    /// </summary>
    public string Provider { get; init; } = "Qdrant";

    /// <summary>
    /// Vector store endpoint from appsettings.
    /// </summary>
    public string Endpoint { get; init; } = "http://localhost:6333";

    /// <summary>
    /// Collection name used for document chunks.
    /// </summary>
    public string CollectionName { get; init; } = "documents";
}
