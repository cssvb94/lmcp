namespace LMCP.Core.Models.Agent;

/// <summary>
///     Request to initiate handshake with the agent system
/// </summary>
public class AgentHandshakeRequest
{
    /// <summary>
    ///     Identity of the requesting agent
    /// </summary>
    public AgentIdentity Identity { get; set; } = new();

    /// <summary>
    ///     Capabilities offered by the requesting agent
    /// </summary>
    public AgentCapabilities Capabilities { get; set; } = new();

    /// <summary>
    ///     List of protocols the agent wants to use (ordered by preference)
    /// </summary>
    public List<string> DesiredProtocols { get; set; } = new() { "mcp" };

    /// <summary>
    ///     Session timeout preference in minutes
    /// </summary>
    public int SessionTimeoutMinutes { get; set; } = 30;

    /// <summary>
    ///     Additional metadata for the handshake
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();

    /// <summary>
    ///     Timestamp when the handshake was initiated
    /// </summary>
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    ///     Random nonce to prevent replay attacks
    /// </summary>
    public string Nonce { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>
    ///     Request identifier for tracking
    /// </summary>
    public string RequestId { get; set; } = Guid.NewGuid().ToString();
}