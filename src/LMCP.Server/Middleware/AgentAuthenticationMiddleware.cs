using System.Security.Claims;
using LMCP.Server.Services.Agent;

namespace LMCP.Server.Middleware;

/// <summary>
///     Middleware for handling agent authentication via JWT tokens
/// </summary>
public class AgentAuthenticationMiddleware
{
    private readonly ILogger<AgentAuthenticationMiddleware> _logger;
    private readonly RequestDelegate _next;

    public AgentAuthenticationMiddleware(RequestDelegate next, ILogger<AgentAuthenticationMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IAgentAuthenticationService authService)
    {
        // Only check authentication for agent API endpoints
        if (context.Request.Path.StartsWithSegments("/api/agent") &&
            !context.Request.Path.StartsWithSegments("/api/agent/handshake/initiate"))
        {
            var token = context.Request.Headers.Authorization.FirstOrDefault()?.Split(" ").Last();

            if (!string.IsNullOrEmpty(token))
            {
                try
                {
                    var identity = await authService.ValidateAgentTokenAsync(token);
                    if (identity != null)
                    {
                        var claims = new List<Claim>
                        {
                            new(ClaimTypes.NameIdentifier, identity.Id),
                            new(ClaimTypes.Name, identity.Name),
                            new("AgentId", identity.Id)
                        };

                        var claimsIdentity = new ClaimsIdentity(claims, "AgentAuth");
                        context.User = new ClaimsPrincipal(claimsIdentity);
                        _logger.LogDebug("Authenticated agent {AgentId}", identity.Id);
                    }
                    else
                    {
                        _logger.LogWarning("Invalid agent token provided for {Path}", context.Request.Path);
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        await context.Response.WriteAsJsonAsync(new { error = "Invalid authentication token" });
                        return;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error validating agent token");
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsJsonAsync(new { error = "Authentication failed" });
                    return;
                }
            }
            else
            {
                // No token provided for protected endpoint
                _logger.LogWarning("No agent token provided for protected endpoint {Path}", context.Request.Path);
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { error = "Authentication required" });
                return;
            }
        }

        await _next(context);
    }
}