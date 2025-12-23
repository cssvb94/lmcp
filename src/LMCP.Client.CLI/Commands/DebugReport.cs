using LMCP.Client.CLI.Services;
using ModelContextProtocol.Protocol;

namespace LMCP.Client.CLI.Commands;

public class DebugReport
{
    public Implementation? ServerInfo { get; set; }
    public List<Tool> McpTools { get; set; } = new();
    public List<ToolSourceInfo> SourceTools { get; set; } = new();
    public List<string> ComparisonIssues { get; set; } = new();
    public List<TestResult> TestResults { get; set; } = new();
    public List<string> Errors { get; set; } = new();
}