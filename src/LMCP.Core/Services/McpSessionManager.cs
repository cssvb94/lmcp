using LMCP.Core.Interfaces;
using LMCP.Core.Models;
using Microsoft.Extensions.Logging;

namespace LMCP.Core.Services;

/// <summary>
///     Implementation of MCP session manager
/// </summary>
public class McpSessionManager : IMcpSessionManager
{
    private readonly ILogger<McpSessionManager> _logger;
    private readonly Dictionary<string, IMcpSession> _sessions = new();

    public McpSessionManager(ILogger<McpSessionManager> logger)
    {
        _logger = logger;
    }

    public Task<IMcpSession?> GetSessionAsync(string sessionId)
    {
        _sessions.TryGetValue(sessionId, out var session);
        return Task.FromResult(session);
    }

    public async Task<IMcpSession> CreateSessionAsync(string clientId, string clientIp)
    {
        var sessionId = Guid.NewGuid().ToString("N")[..8];
        var session = new McpSession(sessionId, clientIp, new Dictionary<string, object>
        {
            ["clientId"] = clientId,
            ["userAgent"] = "MCP Client"
        });

        _sessions[sessionId] = session;

        _logger.LogInformation("🟢 SSE client created {SessionId} from {ClientIP} at {Timestamp}",
            sessionId, clientIp, DateTime.UtcNow);

        return await Task.FromResult(session);
    }

    public Task RemoveSessionAsync(string sessionId)
    {
        if (_sessions.Remove(sessionId, out var session))
        {
            var duration = DateTime.UtcNow - session.CreatedAt;
            _logger.LogInformation("🔴 SSE client removed {SessionId} after {Duration}ms",
                sessionId, (long)duration.TotalMilliseconds);
        }

        return Task.CompletedTask;
    }

    public Task<IEnumerable<IMcpSession>> GetActiveSessionsAsync()
    {
        return Task.FromResult(_sessions.Values.AsEnumerable());
    }
}