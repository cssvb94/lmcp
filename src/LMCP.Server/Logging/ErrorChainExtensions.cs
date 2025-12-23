using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace LMCP.Server.Logging;

/// <summary>
/// Extensions for comprehensive error chain analysis
/// </summary>
public static class ErrorChainExtensions
{
    /// <summary>
    /// Logs complete error chain with nested exception analysis
    /// </summary>
    public static void LogErrorChain(this ILogger logger, Exception ex, string operation,
        Dictionary<string, object>? context = null)
    {
        var errorChain = new List<Dictionary<string, object>>();
        var currentException = ex;
        int depth = 0;

        while (currentException != null && depth < 5) // Limit depth to prevent infinite loops
        {
            errorChain.Add(new Dictionary<string, object>
            {
                ["Depth"] = depth,
                ["Type"] = currentException.GetType().FullName ?? "Unknown",
                ["Message"] = currentException.Message ?? "No message available",
                ["Source"] = currentException.Source ?? "Unknown",
                ["StackTrace"] = currentException.StackTrace ?? "No stack trace available",
                ["TargetSite"] = currentException.TargetSite?.ToString() ?? "Unknown",
                ["HResult"] = currentException.HResult,
                ["HasInnerException"] = currentException.InnerException != null
            });

            currentException = currentException.InnerException;
            depth++;
        }

        var errorAnalysis = new
        {
            Operation = operation,
            Timestamp = DateTime.UtcNow,
            ErrorChain = errorChain,
            Context = context ?? new Dictionary<string, object>(),
            Environment = new
            {
                OS = Environment.OSVersion.ToString(),
                Framework = Environment.Version.ToString(),
                ProcessId = Environment.ProcessId,
                ThreadId = Environment.CurrentManagedThreadId,
                WorkingSet = Environment.WorkingSet,
                TotalMemory = GC.GetTotalMemory(false)
            }
        };

        logger.LogError("[ERROR_CHAIN] {ErrorAnalysis}",
            JsonSerializer.Serialize(errorAnalysis, new JsonSerializerOptions {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            }));
    }

    /// <summary>
    /// Logs error with performance impact analysis
    /// </summary>
    public static void LogErrorWithImpact(this ILogger logger, Exception ex, string operation,
        TimeSpan operationDuration, long memoryDelta, object? context = null)
    {
        var errorImpact = new
        {
            Operation = operation,
            Duration = operationDuration.TotalMilliseconds,
            MemoryDelta = memoryDelta,
            MemoryDeltaMB = memoryDelta / 1024.0 / 1024.0,
            ExceptionType = ex.GetType().Name,
            ExceptionMessage = ex.Message,
            Context = context ?? new Dictionary<string, object>(),
            Timestamp = DateTime.UtcNow
        };

        logger.LogError(ex, "[ERROR_IMPACT] {ErrorImpact}",
            JsonSerializer.Serialize(errorImpact, new JsonSerializerOptions { WriteIndented = false }));
    }
}