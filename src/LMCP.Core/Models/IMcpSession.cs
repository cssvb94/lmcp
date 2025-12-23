namespace LMCP.Core.Models;

/// <summary>
///     Represents an MCP client session
/// </summary>
public interface IMcpSession
{
    /// <summary>
    ///     Unique session identifier
    /// </summary>
    string SessionId { get; }

    /// <summary>
    ///     Client IP address
    /// </summary>
    string ClientIp { get; }

    /// <summary>
    ///     When the session was created
    /// </summary>
    DateTime CreatedAt { get; }

    /// <summary>
    ///     When the session was last active
    /// </summary>
    DateTime LastActiveAt { get; }

    /// <summary>
    ///     Session metadata
    /// </summary>
    IDictionary<string, object> Metadata { get; }
}