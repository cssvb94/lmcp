using LMCP.Core.Models.Roslynator;

namespace LMCP.Server.Services.Roslynator;

public interface IRoslynatorCliService
{
    Task<RoslynatorAnalysisResult> AnalyzeAsync(string targetPath, string[]? analyzers = null,
        Dictionary<string, string>? additionalOptions = null);

    Task<RoslynatorAnalysisResult> FixAsync(string targetPath, string[]? diagnostics = null, string[]? analyzers = null,
        Dictionary<string, string>? additionalOptions = null);

    Task<RoslynatorAnalysisResult> ListSymbolsAsync(string targetPath, string? symbolKind = null,
        string? visibility = null, int depth = 3, Dictionary<string, string>? additionalOptions = null);

    Task<RoslynatorAnalysisResult> FindSymbolAsync(string targetPath, string symbolName, string? symbolKind = null,
        Dictionary<string, string>? additionalOptions = null);

    Task<RoslynatorAnalysisResult> FormatAsync(string targetPath, Dictionary<string, string>? additionalOptions = null);

    Task<RoslynatorAnalysisResult> SpellCheckAsync(string targetPath, string[]? scope = null,
        Dictionary<string, string>? additionalOptions = null);

    Task<RoslynatorAnalysisResult> CountLinesAsync(string targetPath, bool logicalLines = false,
        Dictionary<string, string>? additionalOptions = null);
}