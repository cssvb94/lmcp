using System.ComponentModel;
using ModelContextProtocol.Server;

namespace LMCP.Server.Tools;

[McpServerToolType]
public class EchoTool
{
    [McpServerTool]
    [Description("Echoes the message back to the client with structured response.")]
    public EchoResponse Echo(
        [Description("The message to echo")] string message,
        ILogger<EchoTool> logger)
    {
        logger.LogInformation("🔨 Echo tool called with params {@Params}", new { message });

        var result = new EchoResponse
        {
            OriginalMessage = message,
            EchoedMessage = $"Echo: {message}",
            Timestamp = DateTime.UtcNow,
            ToolName = "echo"
        };

        logger.LogInformation("✅ Echo tool completed in {Duration}ms", 0);

        return result;
    }

    [McpServerTool]
    [Description("Echoes the message in reverse with structured response.")]
    public EchoResponse ReverseEcho(
        [Description("The message to reverse")]
        string message,
        ILogger<EchoTool> logger)
    {
        logger.LogInformation("🔨 ReverseEcho tool called with params {@Params}", new { message });

        var reversed = new string(message.Reverse().ToArray());

        var result = new EchoResponse
        {
            OriginalMessage = message,
            EchoedMessage = $"Reversed: {reversed}",
            Timestamp = DateTime.UtcNow,
            ToolName = "reverseEcho"
        };

        logger.LogInformation("✅ ReverseEcho tool completed in {Duration}ms", 0);

        return result;
    }
}

/// <summary>
///     Structured echo response
/// </summary>
public class EchoResponse
{
    public string ToolName { get; set; } = string.Empty;
    public string OriginalMessage { get; set; } = string.Empty;
    public string EchoedMessage { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}