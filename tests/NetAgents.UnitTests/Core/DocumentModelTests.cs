using FluentAssertions;
using NetAgents.Core.Models;

namespace NetAgents.UnitTests.Core;

public sealed class DocumentModelTests
{
    [Fact]
    public void DocumentChunk_PreservesSourceIdentityForSearchResults()
    {
        var chunk = new DocumentChunk(
            "doc-1-0",
            "doc-1",
            "/docs/agent.md",
            0,
            "Agents use tools.",
            new Dictionary<string, string>
            {
                ["section"] = "tools"
            });

        var result = new SearchResult(chunk, 0.91, 1);

        result.Chunk.DocumentId.Should().Be("doc-1");
        result.Chunk.Source.Should().Be("/docs/agent.md");
        result.Chunk.Metadata.Should().ContainKey("section").WhoseValue.Should().Be("tools");
        result.Score.Should().Be(0.91);
        result.Rank.Should().Be(1);
    }
}
