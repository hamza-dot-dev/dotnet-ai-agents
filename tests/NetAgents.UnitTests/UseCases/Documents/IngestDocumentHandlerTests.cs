using FluentAssertions;
using NetAgents.Application.UseCases.Knowledge;
using NetAgents.Core.Interfaces;
using NetAgents.Core.Models;

namespace NetAgents.UnitTests.UseCases.Knowledge;

public sealed class IngestDocumentHandlerTests
{
    [Fact]
    public async Task HandleAsync_CreatesDocumentAndReturnsChunkIds()
    {
        var ingester = new RecordingDocumentIngester();
        var handler = new IngestDocumentHandler(ingester);

        var response = await handler.HandleAsync(new IngestDocumentCommand(
            "doc-1",
            "/docs/source.md",
            "Source content"));

        ingester.Document.Should().NotBeNull();
        ingester.Document!.Id.Should().Be("doc-1");
        response.DocumentId.Should().Be("doc-1");
        response.ChunkCount.Should().Be(2);
        response.ChunkIds.Should().Equal("chunk-1", "chunk-2");
    }

    private sealed class RecordingDocumentIngester : IKnowledgeIngester
    {
        public Document? Document { get; private set; }

        public ValueTask<IReadOnlyList<DocumentChunk>> ChunkAsync(
            Document document,
            CancellationToken cancellationToken = default) =>
            ValueTask.FromResult<IReadOnlyList<DocumentChunk>>(NewChunks(document));

        public ValueTask<IReadOnlyList<DocumentChunk>> IngestAsync(
            Document document,
            CancellationToken cancellationToken = default)
        {
            Document = document;
            return ValueTask.FromResult<IReadOnlyList<DocumentChunk>>(NewChunks(document));
        }

        private static DocumentChunk[] NewChunks(Document document) =>
        [
            new("chunk-1", document.Id, document.Source, 0, "First"),
            new("chunk-2", document.Id, document.Source, 1, "Second")
        ];
    }
}
