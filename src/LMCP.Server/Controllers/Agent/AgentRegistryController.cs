using LMCP.Core.Models.Agent;
using LMCP.Server.Services.Agent;
using Microsoft.AspNetCore.Mvc;

namespace LMCP.Server.Controllers.Agent;

/// <summary>
///     Controller for agent registry management and discovery
/// </summary>
[ApiController]
[Route("api/agent/registry")]
[Produces("application/json")]
public class AgentRegistryController : ControllerBase
{
    private readonly ILogger<AgentRegistryController> _logger;
    private readonly IAgentRegistryService _registryService;

    public AgentRegistryController(
        IAgentRegistryService registryService,
        ILogger<AgentRegistryController> logger)
    {
        _registryService = registryService;
        _logger = logger;
    }

    /// <summary>
    ///     Registers an agent with the registry
    /// </summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AgentRegistryEntry), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AgentRegistryEntry>> RegisterAgent([FromBody] RegisterAgentRequest request)
    {
        if (request == null || request.Identity == null)
            return BadRequest("Invalid registration request");

        try
        {
            var entry = await _registryService.RegisterAgentAsync(request.Identity,
                request.Capabilities ?? new AgentCapabilities());
            return Ok(entry);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registering agent {AgentId}", request.Identity.Id);
            return StatusCode(500, new { error = "Failed to register agent" });
        }
    }

    /// <summary>
    ///     Gets all registered agents
    /// </summary>
    [HttpGet("list")]
    [ProducesResponseType(typeof(IEnumerable<AgentRegistryEntry>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<AgentRegistryEntry>>> GetAgents()
    {
        var agents = await _registryService.GetAgentsAsync();
        return Ok(agents);
    }

    /// <summary>
    ///     Gets a specific agent by ID
    /// </summary>
    [HttpGet("{agentId}")]
    [ProducesResponseType(typeof(AgentRegistryEntry), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AgentRegistryEntry>> GetAgent(string agentId)
    {
        var agent = await _registryService.GetAgentAsync(agentId);
        if (agent == null)
            return NotFound($"Agent with IDs {agentId} not found");

        return Ok(agent);
    }

    /// <summary>
    ///     Unregisters an agent
    /// </summary>
    [HttpDelete("{agentId}")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    public async Task<ActionResult<bool>> UnregisterAgent(string agentId)
    {
        var result = await _registryService.UnregisterAgentAsync(agentId);
        return Ok(result);
    }

    /// <summary>
    ///     Updates agent status (heartbeat/online/offline)
    /// </summary>
    [HttpPost("status")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    public async Task<ActionResult<bool>> UpdateStatus([FromBody] UpdateStatusRequest request)
    {
        if (string.IsNullOrEmpty(request.AgentId))
            return BadRequest("AgentId is required");

        var result = await _registryService.UpdateAgentStatusAsync(request.AgentId, request.Status);
        return Ok(result);
    }

    /// <summary>
    ///     Updates agent health info
    /// </summary>
    [HttpPost("health")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    public async Task<ActionResult<bool>> UpdateHealth([FromBody] UpdateHealthRequest request)
    {
        if (string.IsNullOrEmpty(request.AgentId) || request.Health == null)
            return BadRequest("Valid AgentId and Health info are required");

        var result = await _registryService.UpdateAgentHealthAsync(request.AgentId, request.Health);
        return Ok(result);
    }

    /// <summary>
    ///     specific request model for registration to combine identity and capabilities
    /// </summary>
    public class RegisterAgentRequest
    {
        public AgentIdentity Identity { get; set; } = new();
        public AgentCapabilities Capabilities { get; set; } = new();
    }

    public class UpdateStatusRequest
    {
        public string AgentId { get; } = string.Empty;
        public AgentStatus Status { get; set; }
    }

    public class UpdateHealthRequest
    {
        public string AgentId { get; } = string.Empty;
        public AgentHealthInfo Health { get; set; } = new();
    }
}