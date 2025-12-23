using LMCP.Core.Interfaces;
using LMCP.Core.Services;
using LMCP.Server.Services.Agent;
using LMCP.Server.Services.AI;
using LMCP.Server.Services.JetBrains;
using LMCP.Server.Services.Memory;
using LMCP.Server.Services.Roslynator;
using LMCP.Server.Services.Search;
using LMCP.Server.Services.Storage;
using LMCP.Server.Services;
using Microsoft.Extensions.Options;

namespace LMCP.Server.Configuration;

public static class ServiceCollectionExtensions
{
    public static void AddLMCPServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure settings
        services.Configure<McpServerSettings>(configuration.GetSection("McpServer"));

        // Configure nested Memory settings properly
        services.Configure<MemorySettings>(configuration.GetSection("Memory"));
        services.Configure<StorageSettings>(configuration.GetSection("Memory:Storage"));
        services.Configure<OllamaSettings>(configuration.GetSection("Memory:Ollama"));
        services.Configure<SearchSettings>(configuration.GetSection("Memory:Search"));
        services.Configure<OptimizationSettings>(configuration.GetSection("Memory:Optimization"));

        services.Configure<AgentHandshakeSettings>(configuration.GetSection("AgentHandshake"));
        services.Configure<AgentRegistrySettings>(configuration.GetSection("AgentRegistry"));
        services.Configure<SecuritySettings>(configuration.GetSection("McpServer:Security"));
        services.Configure<RoslynatorSettings>(configuration.GetSection("Roslynator"));
        services.Configure<JetBrainsSettings>(configuration.GetSection("JetBrains"));

        // Register core services
        services.AddHttpContextAccessor();
        services.AddMemoryCache();
        services.AddSingleton<IMcpSessionManager, McpSessionManager>();

        // Register Roslynator services
        services.AddSingleton<IRoslynatorCliService>(sp =>
            new RoslynatorCliService(
                sp.GetRequiredService<ILogger<RoslynatorCliService>>(),
                sp.GetRequiredService<IOptions<RoslynatorSettings>>().Value));
        services.AddSingleton<IWorkspaceManager, WorkspaceManager>();
        services.AddSingleton<ISecurityValidator>(sp =>
            new SecurityValidator(
                sp.GetRequiredService<ILogger<SecurityValidator>>(),
                sp.GetRequiredService<IOptions<RoslynatorSettings>>().Value));

        // Register JetBrains services
        services.AddSingleton<IJetBrainsCliService, JetBrainsCliService>();

        // Register Code Complexity services
        services.AddSingleton<ICodeComplexityService, CodeComplexityService>();

        // Register NuGet Security services
        services.AddSingleton<INuGetSecurityService, NuGetSecurityService>();

        // Register Assembly Security services
        services.AddSingleton<IAssemblySecurityService, AssemblySecurityService>();

        // Register Secrets Detection services
        services.AddSingleton<ISecretsDetectionService, SecretsDetectionService>();

        // Register Performance Profiling services
        services.AddSingleton<IPerformanceProfilingService, PerformanceProfilingService>();

        // Register Architecture Compliance services
        services.AddSingleton<IArchitectureComplianceService, ArchitectureComplianceService>();

        // Register OWASP Security services
        services.AddSingleton<IOwaspSecurityService, OwaspSecurityService>();

        // Register Agent services
        services.AddSingleton<IAgentAuthenticationService, AgentAuthenticationService>();
        services.AddSingleton<IAgentRegistryService>(sp =>
            new AgentRegistryService(
                sp.GetRequiredService<IOptions<AgentRegistrySettings>>().Value,
                sp.GetRequiredService<ILogger<AgentRegistryService>>()));

        services.AddSingleton<IAgentHandshakeService>(sp =>
            new AgentHandshakeService(
                sp.GetRequiredService<IOptions<AgentHandshakeSettings>>().Value,
                sp.GetRequiredService<IAgentRegistryService>(),
                sp.GetRequiredService<ILogger<AgentHandshakeService>>()));

        // Register Memory and AI services
        services.AddHttpClient<IEmbeddingService, OllamaEmbeddingService>((sp, client) =>
        {
            var settings = sp.GetRequiredService<IOptions<OllamaSettings>>().Value;
            client.BaseAddress = new Uri(settings.Endpoint);
        });

        services.AddSingleton<IEmbeddingService>(sp =>
            new OllamaEmbeddingService(
                sp.GetRequiredService<IOptions<OllamaSettings>>().Value,
                sp.GetRequiredService<ILogger<OllamaEmbeddingService>>()));

        services.AddSingleton<IMemoryStorage>(sp =>
            new JsonMemoryStorage(
                sp.GetRequiredService<IOptions<StorageSettings>>().Value,
                sp.GetRequiredService<IOptions<OllamaSettings>>().Value,
                sp.GetRequiredService<IOptions<SearchSettings>>().Value,
                sp.GetRequiredService<IOptions<OptimizationSettings>>().Value,
                sp.GetRequiredService<ILogger<JsonMemoryStorage>>()));

        services.AddSingleton<ISemanticSearchService>(sp =>
            new SemanticSearchService(
                sp.GetRequiredService<IMemoryStorage>(),
                sp.GetRequiredService<IEmbeddingService>(),
                sp.GetRequiredService<IOptions<SearchSettings>>().Value,
                sp.GetRequiredService<ILogger<SemanticSearchService>>()));

        services.AddSingleton<IMemoryService, MemoryService>();

        // Register MCP server with official SDK - HTTP transport with SSE support
        services.AddMcpServer()
            .WithHttpTransport()
            .WithToolsFromAssembly();
    }

    public static void ConfigureMcpMiddleware(this WebApplication app)
    {
        // Use custom MCP request logging middleware instead of Serilog request logging
        app.UseMiddleware<McpRequestLoggingMiddleware>();

        // The SDK automatically handles SSE endpoints
        // Just add our custom endpoints for health and info
    }
}