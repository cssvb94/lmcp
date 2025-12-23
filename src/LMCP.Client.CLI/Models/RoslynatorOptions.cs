using System.ComponentModel;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Models;

/// <summary>
///     Options for the roslynator command
/// </summary>
public class RoslynatorOptions : CommandSettings
{
    [CommandOption("--tool")]
    [Description("Tool to run: analyze, fix, symbols, find, format, spell, lines, stats, cache (default: analyze)")]
    public string Tool { get; set; } = "analyze";

    [CommandOption("--target")]
    [Description("REQUIRED: Target .csproj or .sln file path")]
    public string Target { get; set; } = string.Empty;

    // Analysis options
    [CommandOption("--analyzers")]
    [Description("Comma-separated list of analyzer names for analyze/fix tools")]
    public string? Analyzers { get; set; }

    // Fix options
    [CommandOption("--diagnostics")]
    [Description("Comma-separated list of diagnostic IDs to fix")]
    public string? Diagnostics { get; set; }

    // Symbol options
    [CommandOption("--symbol-kind")]
    [Description("Symbol kind filter for symbols/find tools: class, method, property, etc.")]
    public string? SymbolKind { get; set; }

    [CommandOption("--visibility")]
    [Description("Visibility filter for symbols tool: public, private, internal, protected")]
    public string? Visibility { get; set; }

    [CommandOption("--depth")]
    [Description("Maximum depth of symbol hierarchy for symbols tool (default: 3)")]
    public int Depth { get; set; } = 3;

    // Find options
    [CommandOption("--symbol-name")]
    [Description("Name or pattern of symbol to find for find tool")]
    public string? SymbolName { get; set; }

    // Spell check options
    [CommandOption("--scope")]
    [Description("Scope to check for spell tool: comments, identifiers, strings, all")]
    public string? Scope { get; set; }

    // Line count options
    [CommandOption("--logical-lines")]
    [Description("Count logical lines instead of physical lines for lines tool")]
    public bool LogicalLines { get; set; }

    // Output options
    [CommandOption("--filter")]
    [Description("Filter results by severity: error, warning, info, suggestion, or all (default: all)")]
    public string Filter { get; set; } = "all";

    [CommandOption("--limit")]
    [Description("Maximum results to display (default: 20)")]
    public int Limit { get; set; } = 20;

    [CommandOption("--verbose")]
    [Description("Show detailed output including columns and additional information")]
    public bool Verbose { get; set; }

    [CommandOption("--options-json")]
    [Description("Additional options as JSON string")]
    public string? OptionsJson { get; set; }

    // Computed properties for parsing comma-separated values
    public string[]? GetAnalyzersArray()
    {
        return ParseCommaSeparated(Analyzers);
    }

    public string[]? GetDiagnosticsArray()
    {
        return ParseCommaSeparated(Diagnostics);
    }

    public string[]? GetScopeArray()
    {
        return ParseCommaSeparated(Scope);
    }

    private static string[]? ParseCommaSeparated(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}