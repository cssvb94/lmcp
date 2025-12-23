using LMCP.Core.Models.Memory;

namespace LMCP.Server.Services.Storage;

/// <summary>
///     Interface for memory storage operations
/// </summary>
public interface IMemoryStorage
{
    /// <summary>
    ///     Initialize storage and ensure directory structure exists
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    ///     Store a new memory entry
    /// </summary>
    Task StoreAsync(string projectPath, MemoryEntry memory);

    /// <summary>
    ///     Get a memory entry by ID
    /// </summary>
    Task<MemoryEntry?> GetByIdAsync(string projectPath, Guid id);

    /// <summary>
    ///     Update an existing memory entry
    /// </summary>
    Task UpdateAsync(string projectPath, MemoryEntry memory);

    /// <summary>
    ///     Delete a memory entry by ID
    /// </summary>
    Task DeleteAsync(string projectPath, Guid id);

    /// <summary>
    ///     Get all memory entries
    /// </summary>
    Task<IEnumerable<MemoryEntry>> GetAllAsync(string projectPath);

    /// <summary>
    ///     Get memory entries by tags
    /// </summary>
    Task<IEnumerable<MemoryEntry>> GetByTagsAsync(string projectPath, List<string> tags, string matchMode = "any");

    /// <summary>
    ///     Search memories by content
    /// </summary>
    Task<IEnumerable<MemoryEntry>> GetByContentAsync(string projectPath, string content);

    /// <summary>
    ///     Get all memory entries for semantic search (includes embeddings)
    /// </summary>
    Task<IEnumerable<MemoryEntry>> GetAllWithEmbeddingsAsync(string projectPath);

    /// <summary>
    ///     Rebuild the memory index
    /// </summary>
    Task RebuildIndexAsync(string projectPath);

    /// <summary>
    ///     Get storage statistics
    /// </summary>
    Task<Dictionary<string, object>> GetStatsAsync(string projectPath);
}