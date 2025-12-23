namespace LMCP.Server.Middleware;

/// <summary>
///     Middleware to validate handshake requests structure and basic rules before processing
/// </summary>
public class HandshakeValidationMiddleware(RequestDelegate next, ILogger<HandshakeValidationMiddleware> logger)
{
    private const int MaxHandshakeSize = 1024 * 1024; // 1MB limit for handshake payloads
    private readonly ILogger<HandshakeValidationMiddleware> _logger = logger;
    private readonly RequestDelegate _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/api/agent/handshake/initiate") &&
            context.Request.Method == "POST")
        {
            // Validate Content-Type
            if (!context.Request.HasJsonContentType())
            {
                _logger.LogWarning("Invalid content type for handshake from {Ip}", context.Connection.RemoteIpAddress);
                context.Response.StatusCode = StatusCodes.Status415UnsupportedMediaType;
                await context.Response.WriteAsJsonAsync(new { error = "Content-Type must be application/json" });
                return;
            }

            // Validate Content Limit
            if (context.Request.ContentLength > MaxHandshakeSize)
            {
                _logger.LogWarning("Handshake payload too large from {Ip}", context.Connection.RemoteIpAddress);
                context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                await context.Response.WriteAsJsonAsync(new { error = "Handshake payload exceeds limit" });
                return;
            }
        }

        await _next(context);
    }
}