using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using LMCP.Server.Logging;

namespace LMCP.Server.Tools;

/// <summary>
/// Base class for tools with standardized logging capabilities
/// </summary>
public abstract class ToolLoggingBase : IDisposable
{
    protected readonly ILogger Logger;
    protected readonly string ToolName;
    private readonly IDisposable? _performanceScope;

    protected ToolLoggingBase(ILogger logger, string toolName)
    {
        Logger = logger;
        ToolName = toolName;
        _performanceScope = Logger.BeginScope("Tool={ToolName}", toolName);
    }

    /// <summary>
    /// Executes operation with comprehensive logging and error handling
    /// </summary>
    protected async Task<T> ExecuteWithLoggingAsync<T>(string methodName, Func<Task<T>> operation, object? parameters = null)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            Logger.LogToolInvocation(ToolName, methodName, parameters);

            var result = await operation();

            stopwatch.Stop();
            Logger.LogToolCompletion(ToolName, methodName, stopwatch.Elapsed, result);

            return result;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            Logger.LogToolError(ToolName, methodName, ex, new {
                Duration = stopwatch.Elapsed,
                Parameters = parameters
            });
            throw;
        }
    }

    /// <summary>
    /// Executes operation with full context logging including HTTP request details
    /// </summary>
    protected async Task<T> ExecuteWithFullContextAsync<T>(string methodName,
        Func<Task<T>> operation, object? parameters = null, HttpContext? httpContext = null)
    {
        var correlationId = httpContext?.Items["CorrelationId"]?.ToString() ??
                          Guid.NewGuid().ToString("N").Substring(0, 8);

        using var scope = Logger.BeginScope("CorrelationId={CorrelationId}", correlationId);

        // Log request context if available
        if (httpContext != null)
        {
            Logger.LogRequestContext(httpContext, $"{ToolName}.{methodName}");
        }

        // Profile the operation
        return await Logger.MeasureAndLogAsync($"{ToolName}.{methodName}", async () =>
        {
            Logger.LogToolInvocation(ToolName, methodName, parameters);

            try
            {
                var result = await operation();
                Logger.LogToolCompletion(ToolName, methodName, result);
                return result;
            }
            catch (Exception ex)
            {
                Logger.LogErrorChain(ex, $"{ToolName}.{methodName}",
                    new Dictionary<string, object> { ["Parameters"] = parameters ?? new object() });
                throw;
            }
        });
    }

    /// <summary>
    /// Logs debug information specific to this tool
    /// </summary>
    protected void LogToolDebug(string methodName, string message, object? data = null)
    {
        Logger.LogDebug("[TOOL] {Tool}.{Method}: {Message} {Data}",
            ToolName, methodName, message, data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "");
    }

    /// <summary>
    /// Logs tool state snapshots
    /// </summary>
    protected void LogToolState(string methodName, object state)
    {
        Logger.LogStateSnapshot($"{ToolName}.{methodName}", state);
    }

    public void Dispose()
    {
        _performanceScope?.Dispose();
    }
}