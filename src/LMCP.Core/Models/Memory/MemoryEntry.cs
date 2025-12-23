using System.Text.Json.Serialization;

namespace LMCP.Core.Models.Memory;

/// <summary>
///     Represents a memory entry with content, metadata, and embeddings
/// </summary>
public class MemoryEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Content { get; set; } = string.Empty;

    /// <summary>
    ///     Hierarchical tags in format "category.subcategory.item"
    /// </summary>
    public List<string> Tags { get; set; } = new();

    /// <summary>
    ///     Vector embedding for semantic search (768 dimensions for nomic-embed-text)
    /// </summary>
    public float[] Embedding { get; set; } = Array.Empty<float>();

    /// <summary>
    ///     Additional flexible metadata
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    ///     Access tracking for memory optimization
    /// </summary>
    public int AccessCount { get; set; } = 0;

    public DateTime? LastAccessedAt { get; set; }

    /// <summary>
    ///     Importance score (0-10) for memory prioritization
    /// </summary>
    public int Importance { get; set; } = 5;

    /// <summary>
    ///     Optional source identifier
    /// </summary>
    public string? Source { get; set; }

    /// <summary>
    ///     Computed search relevance score (not stored, used in responses)
    /// </summary>
    [JsonIgnore]
    public double? RelevanceScore { get; set; }
}