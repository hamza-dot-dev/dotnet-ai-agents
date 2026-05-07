using FluentAssertions;
using NetAgents.Core.Models;

namespace NetAgents.UnitTests.Core;

public sealed class AgentMessageTests
{
    [Fact]
    public void AgentMessage_CarriesSessionRoleAndMetadata()
    {
        var createdAt = DateTimeOffset.Parse("2026-04-30T12:00:00Z");
        var metadata = new Dictionary<string, string>
        {
            ["agent"] = "primary-agent"
        };

        var message = new AgentMessage(
            "message-1",
            "session-1",
            AgentMessageRole.Assistant,
            "Done",
            createdAt,
            metadata);

        message.Id.Should().Be("message-1");
        message.SessionId.Should().Be("session-1");
        message.Role.Should().Be(AgentMessageRole.Assistant);
        message.Content.Should().Be("Done");
        message.CreatedAtUtc.Should().Be(createdAt);
        message.Metadata.Should().ContainKey("agent").WhoseValue.Should().Be("primary-agent");
    }
}
