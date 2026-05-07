using System.ComponentModel;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace NetAgents.Infrastructure.AI.Plugins;

/// <summary>
/// Agent Framework tool that lets agents call an external HTTP endpoint.
/// </summary>
/// <remarks>
/// Creates the HTTP API plugin.
/// </remarks>
public sealed class HttpApiPlugin(HttpClient httpClient, ILogger<HttpApiPlugin> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient = httpClient;
    private readonly ILogger<HttpApiPlugin> _logger = logger;

    /// <summary>
    /// Sends an HTTP request and returns the response body and status metadata.
    /// </summary>
    [Description("Calls an external HTTP endpoint and returns its response. Use this when the user explicitly asks you to fetch, send, or verify information through an HTTP API.")]
    public async Task<string> CallHttpApiAsync(
        [Description("The absolute HTTP or HTTPS URL to call.")]
        string url,
        [Description("The HTTP method to use, such as GET, POST, PUT, PATCH, or DELETE.")]
        string method = "GET",
        [Description("A JSON object containing request headers. Use an empty object when no headers are needed.")]
        string headersJson = "{}",
        [Description("The request body to send for methods that support a body. Use an empty string when no body is needed.")]
        string body = "",
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);
        ArgumentException.ThrowIfNullOrWhiteSpace(method);

        _logger.LogInformation("[Tool:http-api] {Method} {Url}", method.Trim().ToUpperInvariant(), url);

        using var request = new HttpRequestMessage(new HttpMethod(method.Trim().ToUpperInvariant()), url);
        ApplyHeaders(request, headersJson);

        if (!string.IsNullOrWhiteSpace(body) && AllowsBody(request.Method))
        {
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(request, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("[Tool:http-api] Request failed | {Error}", ex.Message);
            return JsonSerializer.Serialize(
                new HttpApiToolResult(false, null, ex.Message, null, string.Empty),
                JsonOptions);
        }

        using (response)
        {
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            var success = response.IsSuccessStatusCode;
            var statusCode = (int)response.StatusCode;

            _logger.LogInformation(
                "[Tool:http-api] Response {StatusCode} {Result} | {BodyLength} chars",
                statusCode, success ? "OK" : "FAILED", responseBody.Length);

            // The response is bounded so one tool call cannot flood the model context with
            // an unexpectedly large API payload.
            return JsonSerializer.Serialize(
                new HttpApiToolResult(
                    success,
                    statusCode,
                    response.ReasonPhrase ?? string.Empty,
                    response.Headers.ToDictionary(h => h.Key, h => string.Join(",", h.Value)),
                    Truncate(responseBody, 8_000)),
                JsonOptions);
        }
    }

    private static void ApplyHeaders(HttpRequestMessage request, string headersJson)
    {
        var headers = JsonSerializer.Deserialize<Dictionary<string, string>>(headersJson, JsonOptions) ?? [];

        foreach (var header in headers)
        {
            if (header.Key.Equals("Content-Type", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            request.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    private static bool AllowsBody(HttpMethod method) =>
        method == HttpMethod.Post ||
        method == HttpMethod.Put ||
        method == HttpMethod.Patch;

    private static string Truncate(string value, int maxCharacters) =>
        value.Length <= maxCharacters ? value : value[..maxCharacters];

    private sealed record HttpApiToolResult(
        bool Success,
        int? StatusCode,
        string ReasonPhrase,
        IReadOnlyDictionary<string, string>? Headers,
        string Body);
}
