namespace NetAgents.Infrastructure.AI.Memory;

/// <summary>
/// Controls deterministic document chunking before embeddings are generated.
/// </summary>
public sealed class DocumentChunkingOptions
{
    /// <summary>
    /// Maximum characters in a chunk before the ingester looks for a word boundary.
    /// </summary>
    public int MaxChunkCharacters { get; init; } = 1_200;

    /// <summary>
    /// Characters repeated from the previous chunk to preserve local context.
    /// </summary>
    public int OverlapCharacters { get; init; } = 150;
}
