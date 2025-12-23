using LMCP.Core.Models.Agent;

namespace LMCP.Server.Services.Agent;

/// <summary>
///     Interface for agent handshake orchestration
/// </summary>
public interface IAgentHandshakeService
{
    /// <summary>
    ///     Initiate handshake with a requesting agent
    /// </summary>
    Task<AgentHandshakeResponse> InitiateHandshakeAsync(AgentHandshakeRequest request, string clientIp);

    /// <summary>
    ///     Authenticate an existing session
    /// </summary>
    Task<bool> AuthenticateSessionAsync(string sessionId, string? token);

    /// <summary>
    ///     Validate agent capabilities
    /// </summary>
    Task<bool> ValidateCapabilitiesAsync(AgentCapabilities capabilities);

    /// <summary>
    ///     Negotiate protocol between agents
    /// </summary>
    Task<string> NegotiateProtocolAsync(List<string> desiredProtocols, List<string> serverProtocols);

    /// <summary>
    ///     Generate authentication challenge for agent
    /// </summary>
    Task<string?> GenerateAuthenticationChallengeAsync(AgentIdentity identity);

    /// <summary>
    ///     Verify authentication response from agent
    /// </summary>
    Task<bool> VerifyAuthenticationResponseAsync(string challenge, string response);
}