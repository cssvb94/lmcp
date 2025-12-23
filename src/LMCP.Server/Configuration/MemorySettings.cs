namespace LMCP.Server.Configuration;

/// <summary>
///     Configuration settings for memory system
/// </summary>
public class MemorySettings
{
    public StorageSettings Storage { get; set; } = new();
    public OllamaSettings Ollama { get; set; } = new();
    public SearchSettings Search { get; set; } = new();
    public OptimizationSettings Optimization { get; set; } = new();
}