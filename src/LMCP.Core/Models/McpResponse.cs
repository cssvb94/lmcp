namespace LMCP.Core.Models;

/// <summary>
///     Standardized MCP response wrapper
/// </summary>
/// <typeparam name="T">Type of response data</typeparam>
public class McpResponse<T>
{
    /// <summary>
    ///     JSON-RPC version
    /// </summary>
    public string JsonRpc { get; set; } = "2.0";

    /// <summary>
    ///     Request ID
    /// </summary>
    public string? Id { get; set; }

    /// <summary>
    ///     Response result
    /// </summary>
    public McpResult<T>? Result { get; set; }

    /// <summary>
    ///     Error information
    /// </summary>
    public McpError? Error { get; set; }
}

/// <summary>
///     MCP result wrapper
/// </summary>
/// <typeparam name="T">Type of data</typeparam>
public class McpResult<T>
{
    /// <summary>
    ///     Response status
    /// </summary>
    public string Status { get; set; } = "success";

    /// <summary>
    ///     Response data
    /// </summary>
    public T? Data { get; set; }

    /// <summary>
    ///     Response timestamp
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

/// <summary>
///     MCP error wrapper
/// </summary>
public class McpError
{
    /// <summary>
    ///     MCP error code
    /// </summary>
    public int Code { get; set; }

    /// <summary>
    ///     Error message
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    ///     Error details/context
    /// </summary>
    public object? Details { get; set; }

    /// <summary>
    ///     Error timestamp
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

/// <summary>
///     Common MCP error codes
/// </summary>
public static class McpErrorCodes
{
    public const int ParseError = -32700;
    public const int InvalidRequest = -32600;
    public const int MethodNotFound = -32601;
    public const int InvalidParams = -32602;
    public const int InternalError = -32603;
}