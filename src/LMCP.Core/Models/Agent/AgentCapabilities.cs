namespace LMCP.Core.Models.Agent;

/// <summary>
///     Represents the capabilities and metadata of an AI agent
/// </summary>
public class AgentCapabilities
{
    /// <summary>
    ///     Type of agent (LLM, Embedding, Memory, Tool, etc.)
    /// </summary>
    public string AgentType { get; set; } = string.Empty;

    /// <summary>
    ///     List of operations the agent can perform
    /// </summary>
    public List<string> SupportedOperations { get; set; } = new();

    /// <summary>
    ///     Communication protocols supported by this agent
    /// </summary>
    public List<string> SupportedProtocols { get; set; } = new();

    /// <summary>
    ///     Agent version following semantic versioning
    /// </summary>
    public string Version { get; set; } = "1.0.0";

    /// <summary>
    ///     Additional properties specific to the agent type
    /// </summary>
    public Dictionary<string, object> Properties { get; set; } = new();

    /// <summary>
    ///     Maximum message size the agent can handle
    /// </summary>
    public long? MaxMessageSize { get; set; }

    /// <summary>
    ///     Agent priority (0-10, higher is more priority)
    /// </summary>
    public int Priority { get; set; } = 5;

    /// <summary>
    ///     Whether the agent requires authentication
    /// </summary>
    public bool RequiresAuthentication { get; } = false;

    /// <summary>
    ///     Supported content types (text, image, audio, etc.)
    /// </summary>
    public List<string> SupportedContentTypes { get; set; } = new() { "text" };
}