namespace LMCP.Core.Models.Agent;

/// <summary>
///     Enhanced session with agent-specific data and capabilities
/// </summary>
public class AgentSession : IMcpSession
{
    public AgentSession(
        string sessionId,
        string clientIp,
        AgentIdentity agentIdentity,
        AgentCapabilities capabilities,
        string protocol,
        bool isAuthenticated = false,
        DateTime? expiresAt = null,
        IDictionary<string, object>? metadata = null)
    {
        SessionId = sessionId;
        ClientIp = clientIp;
        AgentIdentity = agentIdentity;
        Capabilities = capabilities;
        Protocol = protocol;
        IsAuthenticated = isAuthenticated;
        CreatedAt = DateTime.UtcNow;
        LastActiveAt = DateTime.UtcNow;
        ExpiresAt = expiresAt ?? DateTime.UtcNow.AddMinutes(30);
        Metadata = metadata ?? new Dictionary<string, object>();
    }

    /// <summary>
    ///     Agent identity associated with this session
    /// </summary>
    public AgentIdentity AgentIdentity { get; }

    /// <summary>
    ///     Agent capabilities for this session
    /// </summary>
    public AgentCapabilities Capabilities { get; }

    /// <summary>
    ///     Negotiated protocol for this session
    /// </summary>
    public string Protocol { get; }

    /// <summary>
    ///     Whether this session is authenticated
    /// </summary>
    public bool IsAuthenticated { get; set; }

    /// <summary>
    ///     Session expiration time
    /// </summary>
    public DateTime ExpiresAt { get; private set; }

    /// <summary>
    ///     Authentication challenge if agent needs to authenticate
    /// </summary>
    public string? AuthenticationChallenge { get; set; }

    /// <summary>
    ///     Whether session is currently active and not expired
    /// </summary>
    public bool IsActive => !IsExpired && !string.IsNullOrEmpty(SessionId);

    /// <summary>
    ///     Whether the session has expired
    /// </summary>
    public bool IsExpired => DateTime.UtcNow > ExpiresAt;

    public string SessionId { get; }
    public string ClientIp { get; }
    public DateTime CreatedAt { get; }
    public DateTime LastActiveAt { get; private set; }
    public IDictionary<string, object> Metadata { get; }

    /// <summary>
    ///     Updates the last active timestamp
    /// </summary>
    public void UpdateLastActive()
    {
        LastActiveAt = DateTime.UtcNow;
    }

    /// <summary>
    ///     Extends the session expiration
    /// </summary>
    public void ExtendSession(TimeSpan extension)
    {
        ExpiresAt = ExpiresAt.Add(extension);
        UpdateLastActive();
    }
}