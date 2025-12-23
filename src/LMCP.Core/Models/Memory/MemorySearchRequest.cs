namespace LMCP.Core.Models.Memory;

/// <summary>
///     Parameters for memory search requests
/// </summary>
public class MemorySearchRequest
{
    public string Query { get; set; } = string.Empty;

    public int Limit { get; set; } = 10;

    public double SimilarityThreshold { get; set; } = 0.7;

    /// <summary>
    ///     Filter by hierarchical tags
    /// </summary>
    public List<string>? Tags { get; set; }

    /// <summary>
    ///     Tag matching mode: "all" or "any"
    /// </summary>
    public string TagMatchMode { get; set; } = "any";

    /// <summary>
    ///     Filter by source
    /// </summary>
    public string? Source { get; set; }

    /// <summary>
    ///     Filter by minimum importance score
    /// </summary>
    public int? MinImportance { get; set; }

    /// <summary>
    ///     Filter by creation date range
    /// </summary>
    public DateTime? CreatedAfter { get; set; }

    public DateTime? CreatedBefore { get; set; }

    /// <summary>
    ///     Sort field: "relevance", "created", "updated", "accessed", "importance"
    /// </summary>
    public string SortBy { get; set; } = "relevance";

    /// <summary>
    ///     Sort order: "asc" or "desc"
    /// </summary>
    public string SortOrder { get; set; } = "desc";
}