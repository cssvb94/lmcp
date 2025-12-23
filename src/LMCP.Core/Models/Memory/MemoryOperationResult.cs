using LMCP.Core.Models;

namespace LMCP.Core.Models.Memory;

/// <summary>
///     Standardized response for memory CRUD operations
/// </summary>
public class MemoryOperationResult : ToolResult
{
    public string? MemoryId { get; set; }

    public string Operation { get; set; } = string.Empty;

    /// <summary>
    ///     The memory entry (for successful read operations)
    /// </summary>
    public MemoryEntry? Memory { get; set; }
}