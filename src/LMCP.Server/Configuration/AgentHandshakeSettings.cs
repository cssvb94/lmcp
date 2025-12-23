namespace LMCP.Server.Configuration;

/// <summary>
///     Configuration settings for AI agent handshake protocol
/// </summary>
public class AgentHandshakeSettings
{
    /// <summary>
    ///     Whether agent handshake protocol is enabled
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    ///     Whether authentication is required for agent handshakes
    /// </summary>
    public bool RequireAuthentication { get; set; } = false;

    /// <summary>
    ///     Default timeout for handshake operations in minutes
    /// </summary>
    public TimeSpan DefaultTimeout { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    ///     Supported protocols for agent communication
    /// </summary>
    public List<string> SupportedProtocols { get; set; } = new() { "mcp", "a2a" };

    /// <summary>
    ///     Maximum number of handshake attempts per agent
    /// </summary>
    public int MaxHandshakeAttempts { get; set; } = 3;

    /// <summary>
    ///     Interval for agent discovery in minutes
    /// </summary>
    public TimeSpan DiscoveryInterval { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    ///     Maximum number of agents that can be registered
    /// </summary>
    public int MaxAgents { get; set; } = 100;

    /// <summary>
    ///     Agent session timeout in minutes
    /// </summary>
    public TimeSpan AgentTimeout { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>
    ///     Whether to automatically clean up inactive agents
    /// </summary>
    public bool AutoCleanup { get; set; } = true;

    /// <summary>
    ///     Cleanup interval in hours
    /// </summary>
    public TimeSpan CleanupInterval { get; set; } = TimeSpan.FromHours(1);

    /// <summary>
    ///     Authentication token secret for signing JWT tokens
    /// </summary>
    public string? JwtSecret { get; set; }

    /// <summary>
    ///     JWT token expiration time
    /// </summary>
    public TimeSpan JwtExpiration { get; set; } = TimeSpan.FromHours(24);

    /// <summary>
    ///     Rate limiting requests per minute per agent
    /// </summary>
    public int RateLimitPerMinute { get; set; } = 60;

    /// <summary>
    ///     Whether to enable detailed logging of handshake operations
    /// </summary>
    public bool EnableDetailedLogging { get; set; } = true;
}