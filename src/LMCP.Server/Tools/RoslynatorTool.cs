using System.ComponentModel;
using System.Text.Json;
using LMCP.Core.Models.Roslynator;
using LMCP.Server.Services.Roslynator;
using ModelContextProtocol.Server;

namespace LMCP.Server.Tools;

/// <summary>
///     MCP tools for Roslynator code analysis and refactoring
/// </summary>
[McpServerToolType]
public class RoslynatorTool
{
    private readonly IRoslynatorCliService _cliService;
    private readonly ISecurityValidator _securityValidator;
    private readonly IWorkspaceManager _workspaceManager;

    public RoslynatorTool(
        IRoslynatorCliService cliService,
        IWorkspaceManager workspaceManager,
        ISecurityValidator securityValidator)
    {
        _cliService = cliService;
        _workspaceManager = workspaceManager;
        _securityValidator = securityValidator;
    }

    /// <summary>
    ///     Analyzes C# code for diagnostics and issues using Roslynator
    /// </summary>
    [McpServerTool]
    [Description("Analyzes C# projects/solutions for diagnostics and code issues")]
    public async Task<RoslynatorAnalysisResult> AnalyzeCodeAsync(
        [Description("Path to .csproj or .sln file to analyze")]
        string targetPath,
        [Description("Array of analyzer names to run (e.g., ['Roslynator.Analyzers'])")]
        string[]? analyzers = null,
        [Description("Additional options as JSON string")]
        string? optionsJson = null,
        ILogger<RoslynatorTool>? logger = null)
    {
        logger?.LogInformation("🔨 AnalyzeCode tool called for target: {TargetPath}",
            _securityValidator.SanitizePathForLogging(targetPath));

        try
        {
            // Validate input
            var pathValidation = _securityValidator.ValidateTargetPath(targetPath);
            if (!pathValidation.IsValid) return CreateErrorResult("analyze", pathValidation.ErrorMessage, targetPath);

            var analyzersValidation = _securityValidator.ValidateAnalyzers(analyzers);
            if (!analyzersValidation.IsValid)
                return CreateErrorResult("analyze", analyzersValidation.ErrorMessage, targetPath);

            var optionsValidation = _securityValidator.ValidateAdditionalOptions(ParseOptionsJson(optionsJson));
            if (!optionsValidation.IsValid)
                return CreateErrorResult("analyze", optionsValidation.ErrorMessage, targetPath);

            // Execute analysis (severity filtering is done client-side)
            var result = await _cliService.AnalyzeAsync(
                pathValidation.NormalizedPath,
                analyzers,
                ParseOptionsJson(optionsJson));

            logger?.LogInformation("✅ Analysis completed: {Success}, {DiagnosticCount} diagnostics",
                result.Success, result.Diagnostics.Count);

            return result;
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "❌ Analysis failed");
            return CreateErrorResult("analyze", ex.Message, targetPath);
        }
    }

    /// <summary>
    ///     Automatically fixes code issues detected by Roslynator
    /// </summary>
    [McpServerTool]
    [Description("Automatically fixes code issues using Roslynator")]
    public async Task<RoslynatorAnalysisResult> FixCodeAsync(
        [Description("Path to .csproj or .sln file to fix")]
        string targetPath,
        [Description("Array of diagnostic IDs to fix (e.g., ['RCS1001', 'RCS1002'])")]
        string[]? diagnostics = null,
        [Description("Array of analyzer names to use for fixing")]
        string[]? analyzers = null,
        [Description("Additional options as JSON string")]
        string? optionsJson = null,
        ILogger<RoslynatorTool>? logger = null)
    {
        logger?.LogInformation("🔧 FixCode tool called for target: {TargetPath}",
            _securityValidator.SanitizePathForLogging(targetPath));

        try
        {
            // Validate input
            var pathValidation = _securityValidator.ValidateTargetPath(targetPath);
            if (!pathValidation.IsValid) return CreateErrorResult("fix", pathValidation.ErrorMessage, targetPath);

            var analyzersValidation = _securityValidator.ValidateAnalyzers(analyzers);
            if (!analyzersValidation.IsValid)
                return CreateErrorResult("fix", analyzersValidation.ErrorMessage, targetPath);

            var optionsValidation = _securityValidator.ValidateAdditionalOptions(ParseOptionsJson(optionsJson));
            if (!optionsValidation.IsValid) return CreateErrorResult("fix", optionsValidation.ErrorMessage, targetPath);

            // Execute fix
            var result = await _cliService.FixAsync(
                pathValidation.NormalizedPath,
                diagnostics,
                analyzers,
                ParseOptionsJson(optionsJson));

            logger?.LogInformation("✅ Fix operation completed: {Success}", result.Success);

            return result;
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "❌ Fix operation failed");
            return CreateErrorResult("fix", ex.Message, targetPath);
        }
    }

    /// <summary>
    ///     Lists all symbols in a project or solution
    /// </summary>
    [McpServerTool]
    [Description("Lists all symbols (types, methods, properties) in a C# project or solution")]
    public async Task<RoslynatorAnalysisResult> ListSymbolsAsync(
        [Description("Path to .csproj or .sln file to analyze")]
        string targetPath,
        [Description("Symbol kind filter: 'class', 'method', 'property', 'field', 'event', 'interface' etc.")]
        string? symbolKind = null,
        [Description("Visibility filter: 'public', 'private', 'internal', 'protected'")]
        string? visibility = null,
        [Description("Maximum depth of symbol hierarchy")]
        int depth = 3,
        [Description("Additional options as JSON string")]
        string? optionsJson = null,
        ILogger<RoslynatorTool>? logger = null)
    {
        logger?.LogInformation("📋 ListSymbols tool called for target: {TargetPath}",
            _securityValidator.SanitizePathForLogging(targetPath));

        try
        {
            // Validate input
            var pathValidation = _securityValidator.ValidateTargetPath(targetPath);
            if (!pathValidation.IsValid)
                return CreateErrorResult("list-symbols", pathValidation.ErrorMessage, targetPath);

            var optionsValidation = _securityValidator.ValidateAdditionalOptions(ParseOptionsJson(optionsJson));
            if (!optionsValidation.IsValid)
                return CreateErrorResult("list-symbols", optionsValidation.ErrorMessage, targetPath);

            // Execute symbol listing
            var result = await _cliService.ListSymbolsAsync(
                pathValidation.NormalizedPath,
                symbolKind,
                visibility,
                depth,
                ParseOptionsJson(optionsJson));

            logger?.LogInformation("✅ Symbol listing completed: {Success}, {SymbolCount} symbols",
                result.Success, result.Symbols.Count);

            return result;
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "❌ Symbol listing failed");
            return CreateErrorResult("list-symbols", ex.Message, targetPath);
        }
    }

    /// <summary>
    ///     Finds specific symbols in the codebase
    /// </summary>
    [McpServerTool]
    [Description("Finds specific symbols by name in a C# project or solution")]
    public async Task<RoslynatorAnalysisResult> FindSymbolAsync(
        [Description("Path to .csproj or .sln file to search")]
        string targetPath,
        [Description("Name or pattern of symbol to find")]
        string symbolName,
        [Description("Symbol kind filter: 'class', 'method', 'property', etc.")]
        string? symbolKind = null,
        [Description("Additional options as JSON string")]
        string? optionsJson = null,
        ILogger<RoslynatorTool>? logger = null)
    {
        logger?.LogInformation("🔍 FindSymbol tool called for symbol '{SymbolName}' in target: {TargetPath}",
            symbolName, _securityValidator.SanitizePathForLogging(targetPath));

        try
        {
            // Validate input
            var pathValidation = _securityValidator.ValidateTargetPath(targetPath);
            if (!pathValidation.IsValid)
                return CreateErrorResult("find-symbol", pathValidation.ErrorMessage, targetPath);

            var symbolValidation = _securityValidator.ValidateSymbolName(symbolName);
            if (!symbolValidation.IsValid)
                return CreateErrorResult("find-symbol", symbolValidation.ErrorMessage, targetPath);

            var optionsValidation = _securityValidator.ValidateAdditionalOptions(ParseOptionsJson(optionsJson));
            if (!optionsValidation.IsValid)
                return CreateErrorResult("find-symbol", optionsValidation.ErrorMessage, targetPath);

            // Execute symbol search
            var result = await _cliService.FindSymbolAsync(
                pathValidation.NormalizedPath,
                symbolValidation.NormalizedPath,
                symbolKind,
                ParseOptionsJson(optionsJson));

            logger?.LogInformation("✅ Symbol search completed: {Success}, {SymbolCount} results",
                result.Success, result.Symbols.Count);

            return result;
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "❌ Symbol search failed");
            return CreateErrorResult("find-symbol", ex.Message, targetPath);
        }
    }

    /// <summary>
    ///     Formats code according to coding standards
    /// </summary>
    [McpServerTool]
    [Description("Formats C# code according to coding standards using Roslynator")]
    public async Task<RoslynatorAnalysisResult> FormatCodeAsync(
        [Description("Path to .csproj or .sln file to format")]
        string targetPath,
        [Description("Additional options as JSON string")]
        string? optionsJson = null,
        ILogger<RoslynatorTool>? logger = null)
    {
        logger?.LogInformation("🎨 FormatCode tool called for target: {TargetPath}",
            _securityValidator.SanitizePathForLogging(targetPath));

        try
        {
            // Validate input
            var pathValidation = _securityValidator.ValidateTargetPath(targetPath);
            if (!pathValidation.IsValid) return CreateErrorResult("format", pathValidation.ErrorMessage, targetPath);

            var optionsValidation = _securityValidator.ValidateAdditionalOptions(ParseOptionsJson(optionsJson));
            if (!optionsValidation.IsValid)
                return CreateErrorResult("format", optionsValidation.ErrorMessage, targetPath);

            // Execute formatting
            var result = await _cliService.FormatAsync(
                pathValidation.NormalizedPath,
                ParseOptionsJson(optionsJson));

            logger?.LogInformation("✅ Formatting completed: {Success}", result.Success);

            return result;
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "❌ Formatting failed");
            return CreateErrorResult("format", ex.Message, targetPath);
        }
    }

    /// <summary>
    ///     Checks code for spelling errors and typos
    /// </summary>
    [McpServerTool]
    [Description("Checks code for spelling errors and typos")]
    public async Task<RoslynatorAnalysisResult> SpellCheckAsync(
        [Description("Path to .csproj or .sln file to spell check")]
        string targetPath,
        [Description("Scope to check: 'comments', 'identifiers', 'strings', 'all'")]
        string[]? scope = null,
        [Description("Additional options as JSON string")]
        string? optionsJson = null,
        ILogger<RoslynatorTool>? logger = null)
    {
        logger?.LogInformation("📝 SpellCheck tool called for target: {TargetPath}",
            _securityValidator.SanitizePathForLogging(targetPath));

        try
        {
            // Validate input
            var pathValidation = _securityValidator.ValidateTargetPath(targetPath);
            if (!pathValidation.IsValid)
                return CreateErrorResult("spellcheck", pathValidation.ErrorMessage, targetPath);

            var optionsValidation = _securityValidator.ValidateAdditionalOptions(ParseOptionsJson(optionsJson));
            if (!optionsValidation.IsValid)
                return CreateErrorResult("spellcheck", optionsValidation.ErrorMessage, targetPath);

            // Execute spell check
            var result = await _cliService.SpellCheckAsync(
                pathValidation.NormalizedPath,
                scope,
                ParseOptionsJson(optionsJson));

            logger?.LogInformation("✅ Spell check completed: {Success}, {IssueCount} issues",
                result.Success, result.Diagnostics.Count);

            return result;
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "❌ Spell check failed");
            return CreateErrorResult("spellcheck", ex.Message, targetPath);
        }
    }

    /// <summary>
    ///     Counts lines of code in projects
    /// </summary>
    [McpServerTool]
    [Description("Counts physical or logical lines of code in C# projects")]
    public async Task<RoslynatorAnalysisResult> CountLinesAsync(
        [Description("Path to .csproj or .sln file to analyze")]
        string targetPath,
        [Description("Count logical lines instead of physical lines")]
        bool logicalLines = false,
        [Description("Additional options as JSON string")]
        string? optionsJson = null,
        ILogger<RoslynatorTool>? logger = null)
    {
        logger?.LogInformation("📊 CountLines tool called for {LineType} lines in target: {TargetPath}",
            logicalLines ? "logical" : "physical", _securityValidator.SanitizePathForLogging(targetPath));

        try
        {
            // Validate input
            var pathValidation = _securityValidator.ValidateTargetPath(targetPath);
            if (!pathValidation.IsValid)
                return CreateErrorResult(logicalLines ? "lloc" : "loc", pathValidation.ErrorMessage, targetPath);

            var optionsValidation = _securityValidator.ValidateAdditionalOptions(ParseOptionsJson(optionsJson));
            if (!optionsValidation.IsValid)
                return CreateErrorResult(logicalLines ? "lloc" : "loc", optionsValidation.ErrorMessage, targetPath);

            // Execute line counting
            var result = await _cliService.CountLinesAsync(
                pathValidation.NormalizedPath,
                logicalLines,
                ParseOptionsJson(optionsJson));

            logger?.LogInformation("✅ Line counting completed: {Success}", result.Success);

            return result;
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "❌ Line counting failed");
            return CreateErrorResult(logicalLines ? "lloc" : "loc", ex.Message, targetPath);
        }
    }

    /// <summary>
    ///     Gets workspace and MSBuild statistics
    /// </summary>
    [McpServerTool]
    [Description("Gets Roslynator and MSBuild workspace statistics and health information")]
    public Dictionary<string, object> GetWorkspaceStats(ILogger<RoslynatorTool>? logger = null)
    {
        logger?.LogInformation("📊 GetWorkspaceStats tool called");

        try
        {
            var stats = _workspaceManager.GetWorkspaceStats();

            logger?.LogInformation("✅ Workspace stats retrieved successfully");

            return stats;
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "❌ Failed to get workspace stats");

            return new Dictionary<string, object>
            {
                ["Error"] = ex.Message,
                ["Timestamp"] = DateTime.UtcNow,
                ["Success"] = false
            };
        }
    }

    /// <summary>
    ///     Clears workspace cache
    /// </summary>
    [McpServerTool]
    [Description("Clears Roslyn workspace cache to force reload of projects")]
    public Dictionary<string, object> ClearWorkspaceCache(ILogger<RoslynatorTool>? logger = null)
    {
        logger?.LogInformation("🧹 ClearWorkspaceCache tool called");

        try
        {
            _workspaceManager.ClearCache();

            logger?.LogInformation("✅ Workspace cache cleared successfully");

            return new Dictionary<string, object>
            {
                ["Success"] = true,
                ["Message"] = "Workspace cache cleared successfully",
                ["Timestamp"] = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "❌ Failed to clear workspace cache");

            return new Dictionary<string, object>
            {
                ["Success"] = false,
                ["Error"] = ex.Message,
                ["Timestamp"] = DateTime.UtcNow
            };
        }
    }

    private static Dictionary<string, string>? ParseOptionsJson(string? optionsJson)
    {
        if (string.IsNullOrWhiteSpace(optionsJson))
            return null;

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(optionsJson);
        }
        catch
        {
            return null;
        }
    }

    private static RoslynatorAnalysisResult CreateErrorResult(string toolName, string errorMessage, string targetPath)
    {
        return new RoslynatorAnalysisResult
        {
            ToolName = toolName,
            Success = false,
            ErrorMessage = errorMessage,
            TargetPath = targetPath,
            ExecutionTime = TimeSpan.Zero,
            Timestamp = DateTime.UtcNow
        };
    }
}