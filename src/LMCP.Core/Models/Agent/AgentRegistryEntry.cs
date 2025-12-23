namespace LMCP.Core.Models.Agent;

/// <summary>
///     Entry in the agent registry for discovery and management
/// </summary>
public class AgentRegistryEntry
{
    /// <summary>
    ///     Unique identifier for this agent
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    ///     Agent identity information
    /// </summary>
    public AgentIdentity Identity { get; set; } = new();

    /// <summary>
    ///     Agent capabilities
    /// </summary>
    public AgentCapabilities Capabilities { get; set; } = new();

    /// <summary>
    ///     Current status of the agent
    /// </summary>
    public AgentStatus Status { get; set; } = AgentStatus.Offline;

    /// <summary>
    ///     When this agent was last seen
    /// </summary>
    public DateTime LastSeenAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    ///     Host endpoint for the agent
    /// </summary>
    public string? Endpoint { get; set; }

    /// <summary>
    ///     Protocol used for communication
    /// </summary>
    public string Protocol { get; set; } = "mcp";

    /// <summary>
    ///     Session identifier if the agent is currently connected
    /// </summary>
    public string? SessionId { get; set; }

    /// <summary>
    ///     Health check results
    /// </summary>
    public AgentHealthInfo HealthInfo { get; set; } = new();

    /// <summary>
    ///     Registration timestamp
    /// </summary>
    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    ///     Number of successful handshakes
    /// </summary>
    public long HandshakeCount { get; set; } = 0;

    /// <summary>
    ///     Average response time in milliseconds
    /// </summary>
    public double AverageResponseTimeMs { get; set; } = 0;

    /// <summary>
    ///     Whether this agent is currently available
    /// </summary>
    public bool IsAvailable => Status == AgentStatus.Online &&
                               DateTime.UtcNow.Subtract(LastSeenAt).TotalMinutes < 10;

    /// <summary>
    ///     Agent metadata tags for discovery
    /// </summary>
    public List<string> Tags { get; set; } = new();
}

/// <summary>
///     Agent status enumeration
/// </summary>
public enum AgentStatus
{
    Offline,
    Connecting,
    Online,
    Busy,
    Error,
    Maintenance
}

/// <summary>
///     Health information for an agent
/// </summary>
public class AgentHealthInfo
{
    public bool IsHealthy { get; set; } = true;
    public string? StatusMessage { get; set; }
    public Dictionary<string, object> Metrics { get; set; } = new();
    public DateTime LastHealthCheck { get; set; } = DateTime.UtcNow;
    public TimeSpan ResponseTime { get; } = TimeSpan.Zero;
}