using LMCP.Core.Models.Memory;

namespace LMCP.Server.Services.Search;

/// <summary>
///     Interface for semantic search operations
/// </summary>
public interface ISemanticSearchService
{
    /// <summary>
    ///     Search memories using semantic understanding and filters
    /// </summary>
    Task<MemorySearchResponse> SearchAsync(string projectPath, MemorySearchRequest request);

    /// <summary>
    ///     Find related memories based on similarity to a reference memory
    /// </summary>
    Task<MemorySearchResponse> FindRelatedAsync(string projectPath, Guid referenceId, int limit = 5);

    /// <summary>
    ///     Calculate cosine similarity between two embedding vectors
    /// </summary>
    double CalculateSimilarity(float[] embedding1, float[] embedding2);

    /// <summary>
    ///     Batch calculate similarities
    /// </summary>
    Task<List<(MemoryEntry Memory, double Similarity)>> CalculateSimilaritiesAsync(
        string projectPath,
        float[] queryEmbedding,
        IEnumerable<MemoryEntry> memories);
}