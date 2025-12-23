using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace LMCP.Server.Logging;

/// <summary>
/// Extensions for logging HTTP request context information
/// </summary>
public static class RequestContextExtensions
{
    /// <summary>
    /// Logs comprehensive HTTP request context
    /// </summary>
    public static void LogRequestContext(this ILogger logger, HttpContext context, string operation)
    {
        var requestInfo = new
        {
            Method = context.Request.Method,
            Path = context.Request.Path,
            QueryString = context.Request.QueryString.ToString(),
            Headers = context.Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString()),
            UserAgent = context.Request.Headers.UserAgent.ToString(),
            RemoteIp = context.Connection.RemoteIpAddress?.ToString(),
            ContentType = context.Request.ContentType,
            ContentLength = context.Request.ContentLength,
            Protocol = context.Request.Protocol,
            Host = context.Request.Host.ToString(),
            IsHttps = context.Request.IsHttps,
            CorrelationId = context.Items["CorrelationId"]?.ToString()
        };

        logger.LogInformation("[REQUEST] {Operation} - {RequestInfo}",
            operation, JsonSerializer.Serialize(requestInfo, new JsonSerializerOptions { WriteIndented = false }));
    }

    /// <summary>
    /// Logs MCP tool invocation with full context
    /// </summary>
    public static void LogMcpToolInvocation(this ILogger logger, HttpContext context, string toolName, string methodName, object parameters)
    {
        var toolInfo = new
        {
            ToolName = toolName,
            MethodName = methodName,
            Parameters = parameters,
            ClientInfo = new
            {
                UserAgent = context.Request.Headers.UserAgent.ToString(),
                RemoteIp = context.Connection.RemoteIpAddress?.ToString(),
                CorrelationId = context.Items["CorrelationId"]?.ToString()
            },
            Timing = new
            {
                RequestStart = DateTime.UtcNow,
                ServerTimestamp = DateTime.UtcNow.Ticks
            }
        };

        logger.LogInformation("[MCP_TOOL] {ToolName}.{MethodName} invoked - {ToolInfo}",
            toolName, methodName, JsonSerializer.Serialize(toolInfo, new JsonSerializerOptions { WriteIndented = false }));
    }
}