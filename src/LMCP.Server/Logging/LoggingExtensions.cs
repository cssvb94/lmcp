using System.Diagnostics;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace LMCP.Server.Logging;

/// <summary>
/// Standardized logging extensions for consistent logging patterns across the application
/// </summary>
public static class LoggingExtensions
{
    /// <summary>
    /// Logs tool invocation with standardized format
    /// </summary>
    public static void LogToolInvocation(this ILogger logger, string toolName, string methodName, object? parameters = null)
    {
        logger.LogInformation("[TOOL] {Tool}.{Method} invoked with params: {Params}",
            toolName, methodName, parameters != null ? JsonSerializer.Serialize(parameters, new JsonSerializerOptions { WriteIndented = false }) : "none");
    }

    /// <summary>
    /// Logs tool completion with performance metrics
    /// </summary>
    public static void LogToolCompletion(this ILogger logger, string toolName, string methodName, object? result = null)
    {
        logger.LogInformation("[TOOL] {Tool}.{Method} completed. Result: {Result}",
            toolName, methodName, result != null ? JsonSerializer.Serialize(result) : "void");
    }

    /// <summary>
    /// Logs tool completion with timing information
    /// </summary>
    public static void LogToolCompletion(this ILogger logger, string toolName, string methodName, TimeSpan duration, object? result = null)
    {
        logger.LogInformation("[TOOL] {Tool}.{Method} completed in {Duration}ms. Result: {Result}",
            toolName, methodName, duration.TotalMilliseconds, result != null ? JsonSerializer.Serialize(result) : "void");
    }

    /// <summary>
    /// Logs tool errors with comprehensive context
    /// </summary>
    public static void LogToolError(this ILogger logger, string toolName, string methodName, Exception ex, object? context = null)
    {
        logger.LogError(ex, "[TOOL] {Tool}.{Method} failed. Context: {Context}",
            toolName, methodName, context != null ? JsonSerializer.Serialize(context) : "none");
    }

    /// <summary>
    /// Logs service operations with debug level
    /// </summary>
    public static void LogServiceOperation(this ILogger logger, string serviceName, string operation, object? data = null)
    {
        logger.LogDebug("[SERVICE] {Service}.{Operation}: {Data}",
            serviceName, operation, data != null ? JsonSerializer.Serialize(data) : "no data");
    }

    /// <summary>
    /// Logs performance metrics
    /// </summary>
    public static void LogPerformance(this ILogger logger, string operation, TimeSpan duration, object? metrics = null)
    {
        logger.LogInformation("[PERF] {Operation} completed in {Duration}ms. Metrics: {Metrics}",
            operation, duration.TotalMilliseconds, metrics != null ? JsonSerializer.Serialize(metrics) : "none");
    }

    /// <summary>
    /// Logs debug information with structured data
    /// </summary>
    public static void LogDebugInfo(this ILogger logger, string component, string operation, object debugData)
    {
        logger.LogDebug("[DEBUG] {Component}.{Operation}: {DebugData}",
            component, operation, JsonSerializer.Serialize(debugData, new JsonSerializerOptions {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            }));
    }

    /// <summary>
    /// Logs state snapshots for debugging
    /// </summary>
    public static void LogStateSnapshot(this ILogger logger, string component, object state)
    {
        logger.LogDebug("[STATE] {Component} state snapshot: {State}",
            component, JsonSerializer.Serialize(state));
    }

    /// <summary>
    /// Conditionally logs debug information
    /// </summary>
    public static void LogDebugWhen(this ILogger logger, bool condition, string message, params object[] args)
    {
        if (condition && logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug(message, args);
        }
    }

    /// <summary>
    /// Measures and logs operation performance
    /// </summary>
    public static async Task<T> MeasureAndLogAsync<T>(this ILogger logger, string operationName, Func<Task<T>> operation)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var result = await operation();
            stopwatch.Stop();
            logger.LogPerformance(operationName, stopwatch.Elapsed);
            return result;
        }
        catch (Exception)
        {
            stopwatch.Stop();
            logger.LogPerformance($"{operationName}(FAILED)", stopwatch.Elapsed);
            throw;
        }
    }

    /// <summary>
    /// Logs verbose operation details
    /// </summary>
    public static void LogVerboseOperation(this ILogger logger, string operation, Action operationAction)
    {
        logger.LogDebug("[VERBOSE] Starting {Operation}", operation);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            operationAction();
            stopwatch.Stop();
            logger.LogDebug("[VERBOSE] Completed {Operation} in {Duration}ms", operation, stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            logger.LogError(ex, "[VERBOSE] Failed {Operation} after {Duration}ms", operation, stopwatch.ElapsedMilliseconds);
            throw;
        }
    }
}