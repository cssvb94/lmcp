namespace LMCP.Core.Models;

/// <summary>
///     Implementation of MCP session
/// </summary>
public class McpSession : IMcpSession
{
    public McpSession(string sessionId, string clientIp, IDictionary<string, object>? metadata = null)
    {
        SessionId = sessionId;
        ClientIp = clientIp;
        CreatedAt = DateTime.UtcNow;
        LastActiveAt = DateTime.UtcNow;
        Metadata = metadata ?? new Dictionary<string, object>();
    }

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
}