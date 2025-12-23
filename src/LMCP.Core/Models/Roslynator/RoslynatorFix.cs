namespace LMCP.Core.Models.Roslynator;

/// <summary>
///     Represents a code fix available for a diagnostic
/// </summary>
public class RoslynatorFix
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public int LineNumber { get; set; }
    public int ColumnNumber { get; set; }
    public string DiagnosticId { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public List<string> Tags { get; set; } = new();
}