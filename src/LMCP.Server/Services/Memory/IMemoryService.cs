using LMCP.Core.Models.Memory;

namespace LMCP.Server.Services.Memory;

/// <summary>
///     Interface for core memory management operations
/// </summary>
public interface IMemoryService
{
    /// <summary>
    ///     Initialize the memory service and underlying storage
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    ///     Add a new memory entry with automatic embedding generation
    /// </summary>
    Task<MemoryOperationResult> AddMemoryAsync(string projectPath, string content, List<string>? tags = null,
        Dictionary<string, object>? metadata = null, string? source = null, int importance = 5);

    /// <summary>
    ///     Search memories using semantic understanding
    /// </summary>
    Task<MemorySearchResponse> SearchMemoriesAsync(string projectPath, string query, int limit = 10,
        double threshold = 0.7, List<string>? tags = null, string tagMatchMode = "any");

    /// <summary>
    ///     Get a specific memory by ID
    /// </summary>
    Task<MemoryOperationResult> GetMemoryByIdAsync(string projectPath, Guid id);

    /// <summary>
    ///     Update an existing memory entry
    /// </summary>
    Task<MemoryOperationResult> UpdateMemoryAsync(string projectPath, Guid id, string? content = null,
        List<string>? tags = null, Dictionary<string, object>? metadata = null, int? importance = null);

    /// <summary>
    ///     Delete a memory entry
    /// </summary>
    Task<MemoryOperationResult> DeleteMemoryAsync(string projectPath, Guid id);

    /// <summary>
    ///     Search memories by tags (hierarchical matching)
    /// </summary>
    Task<MemorySearchResponse> SearchByTagsAsync(string projectPath, List<string> tags, string mode = "any", int limit = 20);

    /// <summary>
    ///     Find memories related to a reference memory
    /// </summary>
    Task<MemorySearchResponse> RelatedMemoriesAsync(string projectPath, Guid id, int limit = 5);

    /// <summary>
    ///     List all memories with optional filtering and sorting
    /// </summary>
    Task<MemorySearchResponse> ListMemoriesAsync(string projectPath, Dictionary<string, object>? filter = null,
        string sortBy = "CreatedAt", string sortOrder = "desc", int limit = 20);

    /// <summary>
    ///     Rebuild memory index and embeddings if needed
    /// </summary>
    Task<MemoryOperationResult> RebuildIndexAsync(string projectPath);

    /// <summary>
    ///     Get system statistics and health information
    /// </summary>
    Task<Dictionary<string, object>> GetStatsAsync(string projectPath);

    /// <summary>
    ///     Check if the memory service is healthy and operational
    /// </summary>
    Task<bool> IsHealthyAsync();
}