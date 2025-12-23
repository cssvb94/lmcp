using System.Collections.Concurrent;
using System.Text.Json;
using LMCP.Core.Models.Agent;
using LMCP.Server.Configuration;

namespace LMCP.Server.Services.Agent;

/// <summary>
///     Implementation of agent registry service
/// </summary>
public class AgentRegistryService : IAgentRegistryService
{
    private readonly ILogger<AgentRegistryService> _logger;
    private readonly ConcurrentDictionary<string, AgentRegistryEntry> _registry;
    private readonly SemaphoreSlim _semaphore;
    private readonly AgentRegistrySettings _settings;

    public AgentRegistryService(
        AgentRegistrySettings settings,
        ILogger<AgentRegistryService> logger)
    {
        _settings = settings;
        _logger = logger;
        _registry = new ConcurrentDictionary<string, AgentRegistryEntry>();
        _semaphore = new SemaphoreSlim(1, 1);

        _logger.LogInformation(
            "🔧 AgentRegistryService initialized with settings: MaxAgents={MaxAgents}, Timeout={AgentTimeout}",
            _settings.MaxAgents, _settings.AgentTimeout);
    }

    public async Task<AgentRegistryEntry> RegisterAgentAsync(AgentIdentity identity, AgentCapabilities capabilities)
    {
        if (!_settings.Enabled)
        {
            _logger.LogWarning("⚠️ Agent registry is disabled");
            throw new InvalidOperationException("Agent registry is disabled");
        }

        if (_registry.Count >= _settings.MaxAgents)
        {
            _logger.LogWarning("⚠️ Maximum agent capacity reached: {Current}/{Max}", _registry.Count,
                _settings.MaxAgents);
            throw new InvalidOperationException("Maximum agent capacity reached");
        }

        await _semaphore.WaitAsync();
        try
        {
            var agentId = identity.Id;
            if (_registry.TryGetValue(agentId, out var existingEntry))
            {
                _logger.LogInformation("🔄 Updating existing agent registration for {AgentId}", agentId);
                existingEntry.Identity = identity;
                existingEntry.Capabilities = capabilities;
                existingEntry.Status = AgentStatus.Online;
                existingEntry.LastSeenAt = DateTime.UtcNow;
                existingEntry.HandshakeCount++;

                if (_settings.PersistRegistry) await SaveRegistryAsync();

                return existingEntry;
            }

            var entry = new AgentRegistryEntry
            {
                Id = agentId,
                Identity = identity,
                Capabilities = capabilities,
                Status = AgentStatus.Online,
                RegisteredAt = DateTime.UtcNow,
                Protocol = "mcp",
                HealthInfo = new AgentHealthInfo { IsHealthy = true, LastHealthCheck = DateTime.UtcNow }
            };

            if (_registry.TryAdd(agentId, entry))
            {
                entry.HandshakeCount++;
                _logger.LogInformation("🆔 Agent {AgentId} ({Name}) registered successfully",
                    agentId, identity.Name);

                // Persist registry if enabled
                if (_settings.PersistRegistry) await SaveRegistryAsync();

                return entry;
            }

            throw new InvalidOperationException("Failed to register agent");
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<bool> UnregisterAgentAsync(string agentId)
    {
        await _semaphore.WaitAsync();
        try
        {
            if (_registry.TryRemove(agentId, out var entry))
            {
                _logger.LogInformation("🗑️ Agent {AgentId} ({Name}) unregistered successfully",
                    agentId, entry.Identity.Name);

                if (_settings.PersistRegistry) await SaveRegistryAsync();

                return true;
            }

            _logger.LogWarning("⚠️ Agent {AgentId} not found for unregistration", agentId);
            return false;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<IEnumerable<AgentRegistryEntry>> GetAgentsAsync()
    {
        await Task.CompletedTask;
        return _registry.Values.ToList();
    }

    public async Task<AgentRegistryEntry?> GetAgentAsync(string agentId)
    {
        await Task.CompletedTask;
        _registry.TryGetValue(agentId, out var entry);
        return entry;
    }

    public async Task<IEnumerable<AgentRegistryEntry>> FindAgentsByCapabilitiesAsync(List<string> requiredCapabilities)
    {
        await Task.CompletedTask;
        return _registry.Values
            .Where(agent => requiredCapabilities.All(cap =>
                agent.Capabilities.SupportedOperations.Contains(cap, StringComparer.OrdinalIgnoreCase)))
            .ToList();
    }

    public async Task<bool> UpdateAgentStatusAsync(string agentId, AgentStatus status)
    {
        await _semaphore.WaitAsync();
        try
        {
            if (_registry.TryGetValue(agentId, out var entry))
            {
                entry.Status = status;
                entry.LastSeenAt = DateTime.UtcNow;

                _logger.LogInformation("📊 Agent {AgentId} status updated to {Status}", agentId, status);

                if (_settings.PersistRegistry) await SaveRegistryAsync();

                return true;
            }

            _logger.LogWarning("⚠️ Agent {AgentId} not found for status update", agentId);
            return false;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<bool> UpdateAgentHealthAsync(string agentId, AgentHealthInfo healthInfo)
    {
        await _semaphore.WaitAsync();
        try
        {
            if (_registry.TryGetValue(agentId, out var entry))
            {
                entry.HealthInfo = healthInfo;
                entry.LastSeenAt = DateTime.UtcNow;

                // Update average response time
                var totalResponseTime = entry.AverageResponseTimeMs * (entry.HandshakeCount - 1) +
                                        healthInfo.ResponseTime.TotalMilliseconds;
                entry.AverageResponseTimeMs = totalResponseTime / entry.HandshakeCount;

                _logger.LogDebug("💓 Agent {AgentId} health updated: Healthy={Healthy}, ResponseTime={ResponseTime}ms",
                    agentId, healthInfo.IsHealthy, healthInfo.ResponseTime.TotalMilliseconds);

                if (_settings.PersistRegistry) await SaveRegistryAsync();

                return true;
            }

            _logger.LogWarning("⚠️ Agent {AgentId} not found for health update", agentId);
            return false;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<int> CleanupInactiveAgentsAsync()
    {
        if (!_settings.AutoCleanup)
        {
            _logger.LogDebug("🧹 Agent cleanup is disabled");
            return 0;
        }

        await _semaphore.WaitAsync();
        try
        {
            var cutoffTime = DateTime.UtcNow.Subtract(_settings.AgentTimeout);
            var inactiveAgents = _registry.Values
                .Where(agent => agent.Status != AgentStatus.Online &&
                                agent.LastSeenAt < cutoffTime)
                .ToList();

            var cleanedCount = 0;
            foreach (var agent in inactiveAgents)
                if (_registry.TryRemove(agent.Id, out _))
                {
                    cleanedCount++;
                    _logger.LogInformation("🧹 Cleaned up inactive agent {AgentId} ({Name})",
                        agent.Id, agent.Identity.Name);
                }

            if (cleanedCount > 0 && _settings.PersistRegistry) await SaveRegistryAsync();

            _logger.LogInformation("🧹 Agent cleanup completed: {Count} agents removed", cleanedCount);
            return cleanedCount;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<IEnumerable<AgentRegistryEntry>> GetAgentsByStatusAsync(AgentStatus status)
    {
        await Task.CompletedTask;
        return _registry.Values
            .Where(agent => agent.Status == status)
            .ToList();
    }

    public async Task SaveRegistryAsync()
    {
        if (!_settings.PersistRegistry)
        {
            _logger.LogDebug("💾 Registry persistence is disabled");
            return;
        }

        try
        {
            // Ensure directory exists
            var directory = Path.GetDirectoryName(_settings.RegistryFilePath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            var registryData = new
            {
                agents = _registry.Values.ToList(),
                savedAt = DateTime.UtcNow,
                version = "1.0"
            };

            var json = JsonSerializer.Serialize(registryData, new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            await File.WriteAllTextAsync(_settings.RegistryFilePath, json);
            _logger.LogDebug("💾 Agent registry saved to {Path}", _settings.RegistryFilePath);
        }
        catch (Exception ex)
        {
            _logger.LogError("❌ Failed to save agent registry: {Error}", ex.Message);
        }
    }
}