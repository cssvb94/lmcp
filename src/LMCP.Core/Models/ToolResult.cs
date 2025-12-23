namespace LMCP.Core.Models;

/// <summary>
///     Standardized base class for all MCP tool operation results
/// </summary>
public abstract class ToolResult
{
    /// <summary>
    ///     Indicates if the operation completed successfully
    /// </summary>
    public bool Success { get; set; } = true;

    /// <summary>
    ///     Descriptive error message if Success is false
    /// </summary>
    public string ErrorMessage { get; set; } = string.Empty;

    /// <summary>
    ///     Time taken to execute the operation
    /// </summary>
    public TimeSpan ExecutionTime { get; set; }

    /// <summary>
    ///     When the operation was executed
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    ///     Tool-specific additional data
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();
}