namespace LMCP.Core.Models.Memory;

/// <summary>
///     Response from memory search operations
/// </summary>
public class MemorySearchResponse
{
    public List<MemoryEntry> Results { get; set; } = new();

    public int TotalCount { get; set; }

    public string Query { get; set; } = string.Empty;

    public TimeSpan SearchTime { get; set; }

    public bool Success { get; set; } = true;

    public string? ErrorMessage { get; set; }

    /// <summary>
    ///     Search metadata for debugging and optimization
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();
}