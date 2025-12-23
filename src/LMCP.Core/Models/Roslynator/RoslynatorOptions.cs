namespace LMCP.Core.Models.Roslynator;

/// <summary>
///     Options for code analysis operations
/// </summary>
public class CodeAnalysisOptions
{
    /// <summary>
    ///     Array of analyzer names to run
    /// </summary>
    public string[]? Analyzers { get; set; }

    /// <summary>
    ///     Minimum severity level: 'error', 'warning', 'info', 'hidden'
    /// </summary>
    public string Severity { get; set; } = "warning";

    /// <summary>
    ///     Additional options as key-value pairs
    /// </summary>
    public Dictionary<string, string>? AdditionalOptions { get; set; }
}

/// <summary>
///     Options for code fix operations
/// </summary>
public class CodeFixOptions
{
    /// <summary>
    ///     Array of diagnostic IDs to fix
    /// </summary>
    public string[]? Diagnostics { get; set; }

    /// <summary>
    ///     Array of analyzer names to use for fixing
    /// </summary>
    public string[]? Analyzers { get; set; }

    /// <summary>
    ///     Additional options as key-value pairs
    /// </summary>
    public Dictionary<string, string>? AdditionalOptions { get; set; }
}

/// <summary>
///     Options for symbol search operations
/// </summary>
public class SymbolSearchOptions
{
    /// <summary>
    ///     Symbol kind filter: 'class', 'method', 'property', 'field', 'event', 'interface', etc.
    /// </summary>
    public string? SymbolKind { get; set; }

    /// <summary>
    ///     Visibility filter: 'public', 'private', 'internal', 'protected'
    /// </summary>
    public string? Visibility { get; set; }

    /// <summary>
    ///     Maximum depth of symbol hierarchy
    /// </summary>
    public int Depth { get; set; } = 3;

    /// <summary>
    ///     Additional options as key-value pairs
    /// </summary>
    public Dictionary<string, string>? AdditionalOptions { get; set; }
}

/// <summary>
///     Options for spell checking operations
/// </summary>
public class SpellCheckOptions
{
    /// <summary>
    ///     Scope to check: 'comments', 'identifiers', 'strings', 'all'
    /// </summary>
    public string[]? Scope { get; set; }

    /// <summary>
    ///     Additional options as key-value pairs
    /// </summary>
    public Dictionary<string, string>? AdditionalOptions { get; set; }
}

/// <summary>
///     Options for line counting operations
/// </summary>
public class LineCountOptions
{
    /// <summary>
    ///     Count logical lines instead of physical lines
    /// </summary>
    public bool LogicalLines { get; set; }

    /// <summary>
    ///     Additional options as key-value pairs
    /// </summary>
    public Dictionary<string, string>? AdditionalOptions { get; set; }
}

/// <summary>
///     Options for symbol finding operations
/// </summary>
public class SymbolFindOptions
{
    /// <summary>
    ///     Name or pattern of symbol to find
    /// </summary>
    public string SymbolName { get; set; } = string.Empty;

    /// <summary>
    ///     Symbol kind filter: 'class', 'method', 'property', etc.
    /// </summary>
    public string? SymbolKind { get; set; }

    /// <summary>
    ///     Additional options as key-value pairs
    /// </summary>
    public Dictionary<string, string>? AdditionalOptions { get; set; }
}

/// <summary>
///     Options for code formatting operations
/// </summary>
public class CodeFormatOptions
{
    /// <summary>
    ///     Additional options as key-value pairs
    /// </summary>
    public Dictionary<string, string>? AdditionalOptions { get; set; }
}