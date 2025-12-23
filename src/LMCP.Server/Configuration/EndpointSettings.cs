namespace LMCP.Server.Configuration;

/// <summary>
///     Server endpoint configuration
/// </summary>
public class EndpointSettings
{
    /// <summary>
    ///     SSE endpoint path
    /// </summary>
    public string Sse { get; set; } = "/sse";
}