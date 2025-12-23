using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace LMCP.Server.Logging;

/// <summary>
/// Extensions for logging system context information for error analysis
/// </summary>
public static class SystemContextExtensions
{
    /// <summary>
    /// Logs comprehensive error information with system context
    /// </summary>
    public static void LogErrorWithSystemContext(this ILogger logger, Exception ex, string operation, object? context = null)
    {
        var systemInfo = new
        {
            Timestamp = DateTime.UtcNow,
            MachineName = Environment.MachineName,
            ProcessId = Environment.ProcessId,
            ThreadId = Environment.CurrentManagedThreadId,
            FrameworkVersion = Environment.Version.ToString(),
            OSVersion = Environment.OSVersion.ToString(),
            ProcessorCount = Environment.ProcessorCount,
            WorkingSet = Environment.WorkingSet,
            MemoryUsage = GC.GetTotalMemory(false),
            ThreadPoolInfo = new
            {
                AvailableThreads = GetThreadPoolInfo(),
                GCCollections = new
                {
                    Gen0 = GC.CollectionCount(0),
                    Gen1 = GC.CollectionCount(1),
                    Gen2 = GC.CollectionCount(2)
                }
            }
        };

        logger.LogError(ex, "❌ {Operation} failed. System Context: {SystemInfo}. Additional Context: {Context}",
            operation, JsonSerializer.Serialize(systemInfo),
            context != null ? JsonSerializer.Serialize(context) : "none");
    }

    /// <summary>
    /// Logs system state snapshots
    /// </summary>
    public static void LogSystemState(this ILogger logger, string component, string operation)
    {
        var systemState = new
        {
            Timestamp = DateTime.UtcNow,
            Memory = new
            {
                TotalAllocated = GC.GetTotalMemory(false),
                WorkingSet = Environment.WorkingSet,
                PrivateMemory = Environment.WorkingSet
            },
            Threading = new
            {
                ThreadId = Environment.CurrentManagedThreadId,
                ProcessId = Environment.ProcessId,
                AvailableThreads = GetThreadPoolInfo()
            },
            Runtime = new
            {
                FrameworkVersion = Environment.Version.ToString(),
                OSVersion = Environment.OSVersion.ToString(),
                ProcessorCount = Environment.ProcessorCount
            }
        };

        logger.LogInformation("[SYSTEM_STATE] {Component}.{Operation}: {SystemState}",
            component, operation, JsonSerializer.Serialize(systemState));
    }

    private static (int workerThreads, int completionPortThreads) GetThreadPoolInfo()
    {
        ThreadPool.GetAvailableThreads(out int workerThreads, out int completionPortThreads);
        return (workerThreads, completionPortThreads);
    }
}