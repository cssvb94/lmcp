namespace LMCP.Core.Models.Agent;

/// <summary>
///     Represents the identity and authentication information of an AI agent
/// </summary>
public class AgentIdentity
{
    /// <summary>
    ///     Unique identifier for the agent
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    ///     Human-readable name of the agent
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    ///     Agent namespace/organization
    /// </summary>
    public string Namespace { get; set; } = string.Empty;

    /// <summary>
    ///     Authentication token or certificate
    /// </summary>
    public string? Token { get; set; }

    /// <summary>
    ///     Type of authentication (None, JWT, APIKey, Certificate)
    /// </summary>
    public string AuthType { get; set; } = "None";

    /// <summary>
    ///     Timestamp when this identity was issued
    /// </summary>
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    ///     Expiration time for the authentication
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    ///     Additional claims or permissions
    /// </summary>
    public Dictionary<string, object> Claims { get; } = new();

    /// <summary>
    ///     Check if the authentication is still valid
    /// </summary>
    public bool IsValid => !ExpiresAt.HasValue || ExpiresAt.Value > DateTime.UtcNow;

    /// <summary>
    ///     Agent contact information
    /// </summary>
    public AgentContactInfo? Contact { get; set; }
}

/// <summary>
///     Contact information for an agent
/// </summary>
public class AgentContactInfo
{
    public string? Email { get; set; }
    public string? Website { get; set; }
    public string? Repository { get; set; }
    public string? Documentation { get; set; }
}