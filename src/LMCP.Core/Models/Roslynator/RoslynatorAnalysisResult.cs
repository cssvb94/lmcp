namespace LMCP.Core.Models.Roslynator;

/// <summary>
///     Analysis result from Roslynator operations
/// </summary>
public class RoslynatorAnalysisResult
{
    public string ToolName { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
    public List<RoslynatorDiagnostic> Diagnostics { get; } = new();
    public List<RoslynatorFix> Fixes { get; } = new();
    public List<RoslynatorSymbol> Symbols { get; } = new();
    public RoslynatorMetadata Metadata { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string TargetPath { get; set; } = string.Empty;
    public Dictionary<string, object> AdditionalData { get; set; } = new();
}

/// <summary>
///     Metadata about the analysis operation
/// </summary>
public class RoslynatorMetadata
{
    public string RoslynatorVersion { get; set; } = string.Empty;
    public string RoslynVersion { get; set; } = string.Empty;
    public string DotNetVersion { get; set; } = string.Empty;
    public int FilesAnalyzed { get; set; }
    public int ProjectsAnalyzed { get; set; }
    public string OutputFormat { get; set; } = string.Empty;
    public List<string> Analyzers { get; set; } = new();
    public string LogLevel { get; set; } = string.Empty;
    public Dictionary<string, object> Properties { get; set; } = new();
}