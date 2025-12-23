namespace LMCP.Core.Models.Roslynator;

/// <summary>
///     Represents a diagnostic reported by Roslynator analysis
/// </summary>
public class RoslynatorDiagnostic
{
    public string Id { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public int LineNumber { get; set; }
    public int ColumnNumber { get; set; }
    public string EndFilePath { get; set; } = string.Empty;
    public int EndLineNumber { get; set; }
    public int EndColumnNumber { get; set; } = 0;
    public string Category { get; set; } = string.Empty;
    public bool IsEffective { get; set; }
    public string? HelpLink { get; set; }
    public string? SuggestedFix { get; set; }
    public Dictionary<string, object> Properties { get; set; } = new();
}