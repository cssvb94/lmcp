using LMCP.Core.Models.Agent;

namespace LMCP.Server.Services.Agent;

/// <summary>
///     Interface for agent registry management
/// </summary>
public interface IAgentRegistryService
{
    /// <summary>
    ///     Register a new agent in the registry
    /// </summary>
    Task<AgentRegistryEntry> RegisterAgentAsync(AgentIdentity identity, AgentCapabilities capabilities);

    /// <summary>
    ///     Unregister an agent from the registry
    /// </summary>
    Task<bool> UnregisterAgentAsync(string agentId);

    /// <summary>
    ///     Get all registered agents
    /// </summary>
    Task<IEnumerable<AgentRegistryEntry>> GetAgentsAsync();

    /// <summary>
    ///     Get a specific agent by ID
    /// </summary>
    Task<AgentRegistryEntry?> GetAgentAsync(string agentId);

    /// <summary>
    ///     Find agents by capabilities
    /// </summary>
    Task<IEnumerable<AgentRegistryEntry>> FindAgentsByCapabilitiesAsync(List<string> requiredCapabilities);

    /// <summary>
    ///     Update agent status
    /// </summary>
    Task<bool> UpdateAgentStatusAsync(string agentId, AgentStatus status);

    /// <summary>
    ///     Update agent health information
    /// </summary>
    Task<bool> UpdateAgentHealthAsync(string agentId, AgentHealthInfo healthInfo);

    /// <summary>
    ///     Cleanup inactive agents
    /// </summary>
    Task<int> CleanupInactiveAgentsAsync();

    /// <summary>
    ///     Get agents by status
    /// </summary>
    Task<IEnumerable<AgentRegistryEntry>> GetAgentsByStatusAsync(AgentStatus status);

    /// <summary>
    ///     Persist registry to disk
    /// </summary>
    Task SaveRegistryAsync();
}