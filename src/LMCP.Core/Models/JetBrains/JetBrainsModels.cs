namespace LMCP.Core.Models.JetBrains;

/// <summary>
///     Result of a JetBrains InspectCode run
/// </summary>
public class InspectCodeResult
{
    public string ToolName { get; set; } = "InspectCode";
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public List<JetBrainsIssue> Issues { get; } = new();
    public TimeSpan ExecutionTime { get; set; }
    public string TargetPath { get; set; } = string.Empty;
}

/// <summary>
///     Represents a single issue found by InspectCode
/// </summary>
public class JetBrainsIssue
{
    public string TypeId { get; set; } = string.Empty;
    public string File { get; set; } = string.Empty;
    public int Offset { get; set; }
    public int Line { get; set; }
    public string Message { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
}

/// <summary>
///     Result of a JetBrains CleanupCode run
/// </summary>
public class CleanupCodeResult
{
    public string ToolName { get; set; } = "CleanupCode";
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public List<string> ModifiedFiles { get; } = new();
    public TimeSpan ExecutionTime { get; set; }
    public string TargetPath { get; set; } = string.Empty;
}