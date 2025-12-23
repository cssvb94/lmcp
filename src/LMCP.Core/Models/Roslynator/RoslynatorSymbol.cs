namespace LMCP.Core.Models.Roslynator;

/// <summary>
///     Represents a symbol discovered in the codebase
/// </summary>
public class RoslynatorSymbol
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty; // Class, Method, Property, etc.
    public string Visibility { get; set; } = string.Empty; // Public, Private, Internal, etc.
    public string ContainingType { get; set; } = string.Empty;
    public string ContainingNamespace { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public int LineNumber { get; set; }
    public int ColumnNumber { get; set; }
    public string ReturnType { get; set; } = string.Empty;
    public List<string> Parameters { get; set; } = new();
    public List<string> Attributes { get; set; } = new();
    public bool IsStatic { get; set; }
    public bool IsAbstract { get; set; }
    public bool IsVirtual { get; set; }
    public bool IsOverride { get; set; }
    public string AssemblyName { get; set; } = string.Empty;
    public List<string> Interfaces { get; set; } = new();
    public string BaseClass { get; set; } = string.Empty;
    public Dictionary<string, object> Metadata { get; set; } = new();
}