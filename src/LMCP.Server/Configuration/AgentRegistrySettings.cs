namespace LMCP.Server.Configuration;

/// <summary>
///     Configuration settings for agent registry and discovery
/// </summary>
public class AgentRegistrySettings
{
    /// <summary>
    ///     Whether agent registry is enabled
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    ///     Whether to automatically clean up inactive agents
    /// </summary>
    public bool AutoCleanup { get; } = true;

    /// <summary>
    ///     Agent timeout before considering inactive
    /// </summary>
    public TimeSpan AgentTimeout { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>
    ///     Maximum number of agents that can be registered
    /// </summary>
    public int MaxAgents { get; set; } = 100;

    /// <summary>
    ///     Cleanup interval for inactive agents
    /// </summary>
    public TimeSpan CleanupInterval { get; set; } = TimeSpan.FromHours(1);

    /// <summary>
    ///     Whether to persist registry to disk
    /// </summary>
    public bool PersistRegistry { get; set; } = true;

    /// <summary>
    ///     File path for registry persistence
    /// </summary>
    public string RegistryFilePath { get; } = "agents/registry.json";

    /// <summary>
    ///     Whether to enable agent heartbeat monitoring
    /// </summary>
    public bool EnableHeartbeat { get; set; } = true;

    /// <summary>
    ///     Heartbeat interval in seconds
    /// </summary>
    public int HeartbeatIntervalSeconds { get; set; } = 30;

    /// <summary>
    ///     Maximum failed heartbeats before marking agent offline
    /// </summary>
    public int MaxFailedHeartbeats { get; set; } = 3;

    /// <summary>
    ///     Whether to enable agent discovery across network
    /// </summary>
    public bool EnableDiscovery { get; set; } = true;

    /// <summary>
    ///     Discovery broadcast port
    /// </summary>
    public int DiscoveryPort { get; set; } = 8080;

    /// <summary>
    ///     Tags to filter agents in discovery
    /// </summary>
    public List<string> DiscoveryTags { get; } = new();
}