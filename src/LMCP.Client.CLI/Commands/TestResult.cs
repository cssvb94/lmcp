namespace LMCP.Client.CLI.Commands;

public class TestResult
{
    public string ToolName { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? Output { get; set; }
    public string? Error { get; set; }
}