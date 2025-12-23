using LMCP.Core.Models.Agent;

namespace LMCP.Server.Services.Agent;

/// <summary>
///     Interface for agent authentication
/// </summary>
public interface IAgentAuthenticationService
{
    /// <summary>
    ///     Generate JWT token for agent
    /// </summary>
    Task<string> GenerateAgentTokenAsync(AgentIdentity identity, TimeSpan expiration);

    /// <summary>
    ///     Validate JWT token for agent
    /// </summary>
    Task<AgentIdentity?> ValidateAgentTokenAsync(string token);

    /// <summary>
    ///     Verify agent certificate
    /// </summary>
    Task<bool> VerifyAgentCertificateAsync(string certificate);

    /// <summary>
    ///     Get claims from JWT token
    /// </summary>
    Task<Dictionary<string, object>?> GetTokenClaimsAsync(string token);
}