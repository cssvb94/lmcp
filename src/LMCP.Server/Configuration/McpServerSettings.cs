namespace LMCP.Server.Configuration;

/// <summary>
///     Main MCP server settings
/// </summary>
public class McpServerSettings
{
    public string Name { get; set; } = "LMCP Server";
    public string Version { get; set; } = "1.0.0";

    public string ProtocolVersion { get; set; } = "2025-06-18";
    // TODO: Add other settings after build is working
}