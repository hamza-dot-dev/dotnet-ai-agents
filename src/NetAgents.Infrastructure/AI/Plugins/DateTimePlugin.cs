using System.ComponentModel;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace NetAgents.Infrastructure.AI.Plugins;

/// <summary>
/// Agent Framework tool that exposes current time information.
/// </summary>
/// <remarks>
/// Creates the date-time plugin.
/// </remarks>
public sealed class DateTimePlugin(ILogger<DateTimePlugin> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ILogger<DateTimePlugin> _logger = logger;

    /// <summary>
    /// Returns current UTC time and local timezone metadata.
    /// </summary>
    [Description("Returns the current UTC time and the server timezone. Use this when the user asks about dates, deadlines, scheduling, or the current time.")]
    public string GetCurrentTime()
    {
        _logger.LogInformation("[Tool:date-time] Called");
        var now = DateTimeOffset.UtcNow;
        var localZone = TimeZoneInfo.Local;

        // UTC is the canonical value so downstream agents do not mix server-local
        // time with user-facing timezone labels.
        // See: /docs/concepts/03-memory-types.md#time-and-ordering
        return JsonSerializer.Serialize(
            new DateTimeToolResult(
                now,
                localZone.Id,
                localZone.DisplayName,
                localZone.GetUtcOffset(now)),
            JsonOptions);
    }

    private sealed record DateTimeToolResult(
        DateTimeOffset UtcNow,
        string TimeZoneId,
        string TimeZoneDisplayName,
        TimeSpan ServerUtcOffset);
}
