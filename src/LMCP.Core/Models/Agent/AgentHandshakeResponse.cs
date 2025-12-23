namespace LMCP.Core.Models.Agent;

/// <summary>
///     Response to agent handshake request
/// </summary>
public class AgentHandshakeResponse
{
    /// <summary>
    ///     Whether the handshake was successful
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    ///     Assigned session identifier
    /// </summary>
    public string SessionId { get; set; } = string.Empty;

    /// <summary>
    ///     Protocol that was negotiated for this session
    /// </summary>
    public string NegotiatedProtocol { get; set; } = string.Empty;

    /// <summary>
    ///     Server capabilities that will be available to the agent
    /// </summary>
    public AgentCapabilities ServerCapabilities { get; set; } = new();

    /// <summary>
    ///     Whether the agent needs to complete authentication
    /// </summary>
    public bool RequiresAuthentication { get; set; }

    /// <summary>
    ///     Authentication challenge if token is required
    /// </summary>
    public string? AuthenticationChallenge { get; set; }

    /// <summary>
    ///     Session expiration time
    /// </summary>
    public DateTime SessionExpiresAt { get; set; } = DateTime.UtcNow.AddMinutes(30);

    /// <summary>
    ///     Response timestamp
    /// </summary>
    public DateTime RespondedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    ///     Error message if handshake failed
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    ///     Error code for specific failure types
    /// </summary>
    public string? ErrorCode { get; set; }

    /// <summary>
    ///     Additional response metadata
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();
}