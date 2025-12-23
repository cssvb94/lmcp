using LMCP.Server.Configuration;
using LMCP.Server.Middleware;
using LMCP.Server.Services.Memory;
using LMCP.Server.Services.Roslynator;
using Serilog;

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Configure basic Serilog
    builder.Host.UseSerilog((context, configuration) =>
        configuration.ReadFrom.Configuration(context.Configuration));

    // Add LMCP services
    builder.Services.AddLMCPServices(builder.Configuration);

    // Add Controllers for Agent API
    builder.Services.AddControllers();

    var app = builder.Build();

    // Initialize services
    using (var scope = app.Services.CreateScope())
    {
        var memoryService = scope.ServiceProvider.GetRequiredService<IMemoryService>();
        await memoryService.InitializeAsync();

        var workspaceManager = scope.ServiceProvider.GetRequiredService<IWorkspaceManager>();
        _ = workspaceManager; // Initialize lazy loading
    }

    // Configure MCP middleware
    app.ConfigureMcpMiddleware();

    // Configure Correlation ID middleware (must be first)
    app.UseMiddleware<CorrelationIdMiddleware>();

    // Configure Agent Middleware
    app.UseMiddleware<AgentAuthenticationMiddleware>();
    app.UseMiddleware<HandshakeValidationMiddleware>();

    // Map MCP endpoints (required for AspNetCore transport)
    app.MapMcp();

    // Map Agent API Controllers
    app.MapControllers();

    // Health/Info endpoint with Roslynator status
    app.MapGet("/health", (IWorkspaceManager workspaceManager) =>
    {
        var stats = workspaceManager.GetWorkspaceStats();

        return Results.Json(new
        {
            message = "LMCP Server is running with official MCP C# SDK and Roslynator CLI",
            version = "1.0.0",
            protocol = "2025-06-18",
            status = "healthy",
            roslynator = new
            {
                msBuildRegistered = stats.GetValueOrDefault("MSBuildRegistered", false),
                workspaceOpen = stats.GetValueOrDefault("WorkspaceOpen", false),
                solutionProjects = stats.GetValueOrDefault("SolutionProjects", 0),
                solutionDocuments = stats.GetValueOrDefault("SolutionDocuments", 0)
            }
        });
    });

    Console.WriteLine("🚀 Starting LMCP Server with official MCP C# SDK");
    await app.RunAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"💥 Server startup failed: {ex.Message}");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}