namespace LMCP.Server.Configuration;

/// <summary>
///     Settings for Ollama integration
/// </summary>
public class OllamaSettings
{
    /// <summary>
    ///     Ollama API endpoint
    /// </summary>
    public string Endpoint { get; set; } = "http://localhost:11434";

    /// <summary>
    ///     Embedding model to use (nomic-embed-text for best quality)
    /// </summary>
    public string EmbeddingModel { get; set; } = "nomic-embed-text";

    /// <summary>
    ///     Embedding dimensions for the selected model
    /// </summary>
    public int Dimensions { get; set; } = 768;

    /// <summary>
    ///     Timeout for Ollama API calls
    /// </summary>
    public TimeSpan Timeout { get; } = TimeSpan.FromMinutes(1);
}