namespace LMCP.Server.Configuration;

/// <summary>
///     Settings for memory optimization
/// </summary>
public class OptimizationSettings
{
    /// <summary>
    ///     Whether to track memory access patterns
    /// </summary>
    public bool EnableAccessTracking { get; } = true;

    /// <summary>
    ///     Interval for running cleanup and optimization tasks
    /// </summary>
    public TimeSpan CleanupInterval { get; set; } = TimeSpan.FromDays(1);

    /// <summary>
    ///     Maximum age for memories before considering cleanup
    /// </summary>
    public TimeSpan MaxMemoryAge { get; set; } = TimeSpan.FromDays(365);
}