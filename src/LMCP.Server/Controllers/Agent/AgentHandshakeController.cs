using LMCP.Core.Models.Agent;
using LMCP.Server.Services.Agent;
using Microsoft.AspNetCore.Mvc;

namespace LMCP.Server.Controllers.Agent;

/// <summary>
///     Controller for handling agent handshake and authentication
/// </summary>
[ApiController]
[Route("api/agent/handshake")]
[Produces("application/json")]
public class AgentHandshakeController : ControllerBase
{
    private readonly IAgentHandshakeService _handshakeService;
    private readonly ILogger<AgentHandshakeController> _logger;

    public AgentHandshakeController(
        IAgentHandshakeService handshakeService,
        ILogger<AgentHandshakeController> logger)
    {
        _handshakeService = handshakeService;
        _logger = logger;
    }

    /// <summary>
    ///     Initiates a handshake with the LMCP server
    /// </summary>
    /// <param name="request">The handshake request containing agent identity and capabilities</param>
    /// <returns>A handshake response with session details</returns>
    [HttpPost("initiate")]
    [ProducesResponseType(typeof(AgentHandshakeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<AgentHandshakeResponse>> InitiateHandshake([FromBody] AgentHandshakeRequest request)
    {
        try
        {
            if (request == null) return BadRequest("Handshake request cannot be null");

            // Get client IP for security logging
            var clientIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            _logger.LogInformation("Received handshake request from agent {AgentName} ({AgentId}) from IP {ClientIp}",
                request.Identity.Name, request.Identity.Id, clientIp);

            var response = await _handshakeService.InitiateHandshakeAsync(request, clientIp);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing handshake request for agent {AgentId}", request?.Identity?.Id);
            return StatusCode(500, new { error = "An internal error occurred during handshake processing" });
        }
    }

    /// <summary>
    ///     Validates an agent's capabilities against server requirements
    /// </summary>
    /// <param name="capabilities">The capabilities to validate</param>
    /// <returns>True if capabilities are acceptable</returns>
    [HttpPost("validate-capabilities")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<bool>> ValidateCapabilities([FromBody] AgentCapabilities capabilities)
    {
        try
        {
            if (capabilities == null) return BadRequest("Capabilities cannot be null");

            var result = await _handshakeService.ValidateCapabilitiesAsync(capabilities);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating capabilities");
            return StatusCode(500, new { error = "An error occurred during capability validation" });
        }
    }
}