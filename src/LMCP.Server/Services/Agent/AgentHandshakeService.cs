using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using LMCP.Core.Models.Agent;
using LMCP.Server.Configuration;

namespace LMCP.Server.Services.Agent;

/// <summary>
///     Implementation of agent handshake service
/// </summary>
public class AgentHandshakeService : IAgentHandshakeService
{
    private readonly ILogger<AgentHandshakeService> _logger;
    private readonly IAgentRegistryService _registry;
    private readonly ConcurrentDictionary<string, AgentSession> _sessions;
    private readonly AgentHandshakeSettings _settings;

    public AgentHandshakeService(
        AgentHandshakeSettings settings,
        IAgentRegistryService registry,
        ILogger<AgentHandshakeService> logger)
    {
        _settings = settings;
        _registry = registry;
        _logger = logger;
        _sessions = new ConcurrentDictionary<string, AgentSession>();

        _logger.LogInformation(
            "🤝 AgentHandshakeService initialized with settings: Enabled={Enabled}, AuthRequired={RequireAuthentication}",
            _settings.Enabled, _settings.RequireAuthentication);
    }

    public async Task<AgentHandshakeResponse> InitiateHandshakeAsync(AgentHandshakeRequest request, string clientIp)
    {
        if (!_settings.Enabled)
        {
            _logger.LogWarning("⚠️ Agent handshake is disabled");
            return new AgentHandshakeResponse
            {
                Success = false,
                ErrorMessage = "Agent handshake protocol is disabled",
                ErrorCode = "HANDSHAKE_DISABLED",
                RespondedAt = DateTime.UtcNow
            };
        }

        var stopwatch = Stopwatch.StartNew();

        try
        {
            _logger.LogInformation("🤝 Initiating handshake for agent {AgentId} ({Name})",
                request.Identity.Id, request.Identity.Name);

            // Validate agent identity
            if (!ValidateAgentIdentity(request.Identity))
                return new AgentHandshakeResponse
                {
                    Success = false,
                    ErrorMessage = "Invalid agent identity",
                    ErrorCode = "INVALID_IDENTITY",
                    RespondedAt = DateTime.UtcNow
                };

            // Validate capabilities
            var capabilitiesValid = await ValidateCapabilitiesAsync(request.Capabilities);
            if (!capabilitiesValid)
                return new AgentHandshakeResponse
                {
                    Success = false,
                    ErrorMessage = "Invalid agent capabilities",
                    ErrorCode = "INVALID_CAPABILITIES",
                    RespondedAt = DateTime.UtcNow
                };

            // Negotiate protocol
            var negotiatedProtocol =
                await NegotiateProtocolAsync(request.DesiredProtocols, _settings.SupportedProtocols);

            // Generate session ID
            var sessionId = GenerateSessionId();

            // Create session
            var session = new AgentSession(
                sessionId,
                clientIp,
                request.Identity,
                request.Capabilities,
                negotiatedProtocol,
                false,
                DateTime.UtcNow.AddMinutes(request.SessionTimeoutMinutes)
            );

            _sessions.TryAdd(sessionId, session);

            // Register agent if not already registered
            await _registry.RegisterAgentAsync(request.Identity, request.Capabilities);

            // Check if authentication is required
            string? authChallenge = null;
            var requiresAuth = _settings.RequireAuthentication || request.Capabilities.RequiresAuthentication;

            if (requiresAuth) authChallenge = await GenerateAuthenticationChallengeAsync(request.Identity);

            stopwatch.Stop();

            _logger.LogInformation(
                "✅ Handshake initiated for agent {AgentId} in {ElapsedMs}ms - Protocol: {Protocol}, AuthRequired: {AuthRequired}",
                request.Identity.Id, stopwatch.ElapsedMilliseconds, negotiatedProtocol, requiresAuth);

            return new AgentHandshakeResponse
            {
                Success = true,
                SessionId = sessionId,
                NegotiatedProtocol = negotiatedProtocol,
                ServerCapabilities = GetServerCapabilities(),
                RequiresAuthentication = requiresAuth,
                AuthenticationChallenge = authChallenge,
                SessionExpiresAt = session.ExpiresAt,
                RespondedAt = DateTime.UtcNow,
                Metadata = new Dictionary<string, object>
                {
                    ["handshakeDuration"] = stopwatch.ElapsedMilliseconds,
                    ["serverVersion"] = "1.0.0"
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError("❌ Handshake failed for agent {AgentId}: {Error}", request.Identity.Id, ex.Message);

            return new AgentHandshakeResponse
            {
                Success = false,
                ErrorMessage = $"Handshake failed: {ex.Message}",
                ErrorCode = "HANDSHAKE_ERROR",
                RespondedAt = DateTime.UtcNow
            };
        }
    }

    public async Task<bool> AuthenticateSessionAsync(string sessionId, string? token)
    {
        if (!_sessions.TryGetValue(sessionId, out var session))
        {
            _logger.LogWarning("⚠️ Session {SessionId} not found for authentication", sessionId);
            return false;
        }

        if (session.IsAuthenticated)
        {
            _logger.LogWarning("⚠️ Session {SessionId} is already authenticated", sessionId);
            return true; // Already authenticated, return true
        }

        try
        {
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("⚠️ No token provided for session {SessionId}", sessionId);
                return false;
            }

            var isValid = await VerifyAuthenticationResponseAsync(session.AuthenticationChallenge ?? "", token);

            if (isValid)
            {
                // Mark session as authenticated
                session.IsAuthenticated = true;

                _logger.LogInformation("🔐 Session {SessionId} authenticated successfully", sessionId);
                return true;
            }

            _logger.LogWarning("⚠️ Invalid token provided for session {SessionId}", sessionId);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError("❌ Authentication failed for session {SessionId}: {Error}", sessionId, ex.Message);
            return false;
        }
    }

    public Task<bool> ValidateCapabilitiesAsync(AgentCapabilities capabilities)
    {
        try
        {
            // Basic validation - ensure required fields are present
            if (string.IsNullOrEmpty(capabilities.AgentType) ||
                !capabilities.SupportedOperations.Any() ||
                !capabilities.SupportedProtocols.Any())
                return Task.FromResult(false);

            // Validate against supported protocols
            var hasValidProtocol = capabilities.SupportedProtocols
                .Any(protocol => _settings.SupportedProtocols.Contains(protocol, StringComparer.OrdinalIgnoreCase));

            return Task.FromResult(hasValidProtocol);
        }
        catch (Exception ex)
        {
            _logger.LogError("❌ Capability validation failed: {Error}", ex.Message);
            return Task.FromResult(false);
        }
    }

    public async Task<string> NegotiateProtocolAsync(List<string> desiredProtocols, List<string> serverProtocols)
    {
        // Find first matching protocol by preference
        foreach (var protocol in desiredProtocols)
            if (serverProtocols.Contains(protocol, StringComparer.OrdinalIgnoreCase))
            {
                await Task.CompletedTask;
                return protocol;
            }

        // Default to MCP if no match found
        await Task.CompletedTask;
        return "mcp";
    }

    public async Task<string?> GenerateAuthenticationChallengeAsync(AgentIdentity identity)
    {
        try
        {
            // Generate a simple challenge based on agent ID and timestamp
            var challengeData = $"{identity.Id}:{DateTime.UtcNow:yyyyMMddHHmmss}";
            var challengeBytes = Encoding.UTF8.GetBytes(challengeData);
            var challengeHash = SHA256.HashData(challengeBytes);

            await Task.CompletedTask;
            return Convert.ToBase64String(challengeHash);
        }
        catch (Exception ex)
        {
            _logger.LogError("❌ Failed to generate authentication challenge: {Error}", ex.Message);
            return null;
        }
    }

    public async Task<bool> VerifyAuthenticationResponseAsync(string challenge, string response)
    {
        try
        {
            // For demo purposes, we'll use a simple verification
            // In a real implementation, this would verify cryptographic signatures
            await Task.CompletedTask;

            // For now, accept any non-empty response as valid
            return !string.IsNullOrEmpty(response);
        }
        catch (Exception ex)
        {
            _logger.LogError("❌ Failed to verify authentication response: {Error}", ex.Message);
            return false;
        }
    }

    public Task<AgentSession?> GetSessionAsync(string sessionId)
    {
        _sessions.TryGetValue(sessionId, out var session);
        return Task.FromResult(session);
    }

    private bool ValidateAgentIdentity(AgentIdentity identity)
    {
        return !string.IsNullOrEmpty(identity.Id) &&
               !string.IsNullOrEmpty(identity.Name) &&
               identity.IsValid;
    }

    private string GenerateSessionId()
    {
        return Guid.NewGuid().ToString("N");
    }

    private AgentCapabilities GetServerCapabilities()
    {
        return new AgentCapabilities
        {
            AgentType = "Server",
            SupportedOperations = new List<string> { "handshake", "registry", "messaging", "discovery" },
            SupportedProtocols = _settings.SupportedProtocols,
            Version = "1.0.0",
            Properties = new Dictionary<string, object>
            {
                ["maxMessageSize"] = 1024 * 1024, // 1MB
                ["supportsStreaming"] = true,
                ["supportsAuthentication"] = _settings.RequireAuthentication
            }
        };
    }
}