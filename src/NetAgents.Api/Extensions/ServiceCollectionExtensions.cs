using Microsoft.Extensions.Configuration;
using NetAgents.Application.Common;
using NetAgents.Application.UseCases.Extraction;
using NetAgents.Application.UseCases.Knowledge;
using NetAgents.Application.UseCases.Chat;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace NetAgents.Api.Extensions;

/// <summary>
/// Registers API-owned services without moving HTTP concerns into Application.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds controllers, API documentation, use case handlers, and observability.
    /// </summary>
    public static IServiceCollection AddNetAgentsApi(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // Handler registration belongs at the composition root so Application stays free
        // of dependency injection packages and framework attributes.
        services.AddScoped<ICommandHandler<IngestDocumentCommand, IngestDocumentResponse>, IngestDocumentHandler>();
        services.AddScoped<ICommandHandler<SearchDocumentsCommand, IReadOnlyList<SearchDocumentsResponse>>, SearchDocumentsHandler>();
        services.AddScoped<ICommandHandler<ChatCommand, AgentResponse>, ChatHandler>();
        services.AddScoped<ICommandHandler<ExtractSchemaCommand, AgentResponse>, ExtractSchemaHandler>();

        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();

        var obs = configuration.GetSection("Observability");
        if (bool.TryParse(obs["Enabled"], out var enabled) && enabled)
        {
            var serviceName = obs["ServiceName"] ?? "net-agents";

            // Observability.ServiceName becomes the OTel resource name visible in traces.
            services.AddOpenTelemetry()
                .ConfigureResource(r => r.AddService(serviceName))
                .WithTracing(t => t.AddAspNetCoreInstrumentation());
        }

        return services;
    }
}
