using System.Text;
using System.Text.Json;

namespace LMCP.Server.Configuration;

/// <summary>
///     Custom middleware for logging MCP-related requests only
/// </summary>
public class McpRequestLoggingMiddleware(RequestDelegate next, ILogger<McpRequestLoggingMiddleware> logger)
{
    private readonly ILogger<McpRequestLoggingMiddleware> _logger = logger;
    private readonly RequestDelegate _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;

        // Only log MCP-related requests
        if (IsMcpRequest(path))
        {
            var startTime = DateTime.UtcNow;

            // Try to extract tool name if it's a tool call
            string? toolName = null;
            if (context.Request.Method == "POST" && (path.Contains("message") || path.Contains("sse")))
            {
                context.Request.EnableBuffering();
                using var reader = new StreamReader(context.Request.Body, Encoding.UTF8, true, 1024, true);
                var body = await reader.ReadToEndAsync();
                context.Request.Body.Position = 0;

                try
                {
                    using var doc = JsonDocument.Parse(body);
                    if (doc.RootElement.TryGetProperty("method", out var methodProp) &&
                        methodProp.GetString() == "tools/call" &&
                        doc.RootElement.TryGetProperty("params", out var paramsProp) &&
                        paramsProp.TryGetProperty("name", out var nameProp))
                        toolName = nameProp.GetString();
                }
                catch
                {
                    /* Ignore parsing errors */
                }
            }

            if (toolName != null)
                _logger.LogInformation("🌐 MCP Tool Call: {ToolName}", toolName);
            else
                _logger.LogDebug("🌐 MCP request started: {Method} {Path}",
                    context.Request.Method, path);

            try
            {
                await _next(context);

                var duration = DateTime.UtcNow - startTime;
                _logger.LogDebug("✅ MCP request completed: {Method} {Path} in {Duration}ms [{StatusCode}]",
                    context.Request.Method, path, (long)duration.TotalMilliseconds, context.Response.StatusCode);
            }
            catch (Exception ex)
            {
                var duration = DateTime.UtcNow - startTime;
                _logger.LogError(ex, "💥 MCP request failed: {Method} {Path} in {Duration}ms",
                    context.Request.Method, path, (long)duration.TotalMilliseconds);
                throw;
            }
        }
        else
        {
            await _next(context);
        }
    }

    private static bool IsMcpRequest(string path)
    {
        // MCP endpoint patterns based on ModelContextProtocol.AspNetCore
        return path.StartsWith("/mcp", StringComparison.OrdinalIgnoreCase) ||
               path.StartsWith("/sse", StringComparison.OrdinalIgnoreCase) ||
               path.Contains("message", StringComparison.OrdinalIgnoreCase);
    }
}