using LMCP.Core.Models;

namespace LMCP.Core.Interfaces;

/// <summary>
///     Defines contract for MCP session management
/// </summary>
public interface IMcpSessionManager
{
    /// <summary>
    ///     Gets a session by ID
    /// </summary>
    Task<IMcpSession?> GetSessionAsync(string sessionId);

    /// <summary>
    ///     Creates a new session
    /// </summary>
    Task<IMcpSession> CreateSessionAsync(string clientId, string clientIp);

    /// <summary>
    ///     Removes a session
    /// </summary>
    Task RemoveSessionAsync(string sessionId);

    /// <summary>
    ///     Gets all active sessions
    /// </summary>
    Task<IEnumerable<IMcpSession>> GetActiveSessionsAsync();
}