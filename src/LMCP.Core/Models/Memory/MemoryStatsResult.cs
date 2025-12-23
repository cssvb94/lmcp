namespace LMCP.Core.Models.Memory;

/// <summary>
///     Result for memory statistics operations
/// </summary>
public class MemoryStatsResult : ToolResult
{
    /// <summary>
    ///     Memory statistics data
    /// </summary>
    public Dictionary<string, object> Stats { get; set; } = new();

    /// <summary>
    ///     Whether the memory system is healthy
    /// </summary>
    public bool SystemHealthy { get; set; }
}