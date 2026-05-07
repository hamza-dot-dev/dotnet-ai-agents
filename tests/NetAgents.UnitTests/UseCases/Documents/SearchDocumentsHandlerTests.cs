using FluentAssertions;
using NetAgents.Application.UseCases.Knowledge;
using NetAgents.Core.Models;
using NetAgents.Infrastructure.VectorStore;

namespace NetAgents.UnitTests.UseCases.Knowledge;

public sealed class SearchDocumentsHandlerTests
{
    [Fact]
    public async Task HandleAsync_RanksMatchesUsingInMemoryVectorStore()
    {
        var vectorStore = new InMemoryVectorStore();
        await vectorStore.UpsertAsync(NewChunk("chunk-a", "Alpha content"), new[] { 1.0f, 0.0f });
        await vectorStore.UpsertAsync(NewChunk("chunk-b", "Beta content"), new[] { 0.0f, 1.0f });
        var handler = new SearchDocumentsHandler(vectorStore);

        var results = await handler.HandleAsync(new SearchDocumentsCommand(new[] { 0.9f, 0.1f }, 2));

        results.Should().HaveCount(2);
        results[0].ChunkId.Should().Be("chunk-a");
        results[0].Rank.Should().Be(1);
        results[1].ChunkId.Should().Be("chunk-b");
        results[1].Rank.Should().Be(2);
    }

    private static DocumentChunk NewChunk(string id, string content) =>
        new(id, "doc-1", "/docs/source.md", 0, content);
}
