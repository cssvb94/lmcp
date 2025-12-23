namespace LMCP.Server.Services.AI;

/// <summary>
///     Interface for embedding generation services
/// </summary>
public interface IEmbeddingService
{
    /// <summary>
    ///     Generate embedding vector for a single text
    /// </summary>
    Task<float[]> GenerateEmbeddingAsync(string text);

    /// <summary>
    ///     Generate embedding vectors for multiple texts (batch processing)
    /// </summary>
    Task<List<float[]>> GenerateEmbeddingsAsync(IEnumerable<string> texts);

    /// <summary>
    ///     Check if the embedding service is available and healthy
    /// </summary>
    Task<bool> IsHealthyAsync();

    /// <summary>
    ///     Get model information
    /// </summary>
    Task<Dictionary<string, object>> GetModelInfoAsync();
}