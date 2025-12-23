namespace LMCP.Server.Configuration;

/// <summary>
///     Security settings configuration
/// </summary>
public class SecuritySettings
{
    public List<string> AllowedOrigins { get; set; } = new();
    public bool RequireSessionId { get; set; } = false;
    public int SessionTimeoutMinutes { get; set; } = 30;

    /// <summary>
    ///     Whether agent authentication is required
    /// </summary>
    public bool RequireAgentAuthentication { get; set; } = false;

    /// <summary>
    ///     JWT secret for agent token signing
    /// </summary>
    public string? AgentJwtSecret { get; set; }

    /// <summary>
    ///     Agent token expiration time
    /// </summary>
    public TimeSpan AgentJwtExpiration { get; set; } = TimeSpan.FromHours(24);

    /// <summary>
    ///     Whether to validate agent certificates
    /// </summary>
    public bool ValidateAgentCertificates { get; set; } = false;

    /// <summary>
    ///     Trusted agent certificate fingerprints
    /// </summary>
    public List<string> TrustedAgentFingerprints { get; set; } = new();
}