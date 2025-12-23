using LMCP.Core.Models.Roslynator;
using LMCP.Server.Services;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace LMCP.Server.Tools;

/// <summary>
/// MCP tools for analyzing code complexity metrics
/// </summary>
[McpServerToolType]
public class CodeComplexityTool
{
    private readonly ICodeComplexityService _complexityService;
    private readonly ILogger<CodeComplexityTool> _logger;

    public CodeComplexityTool(
        ICodeComplexityService complexityService,
        ILogger<CodeComplexityTool> logger)
    {
        _complexityService = complexityService;
        _logger = logger;
    }

    /// <summary>
    /// Analyzes cyclomatic and cognitive complexity in C# code
    /// </summary>
    [McpServerTool, Description("Analyze cyclomatic and cognitive complexity in C# code")]
    public async Task<ComplexityAnalysisResult> analyze_complexity(
        [Description("Path to C# file or directory")] string targetPath,
        [Description("Complexity threshold (default: 10)")] int threshold = 10,
        [Description("Include cognitive complexity")] bool includeCognitive = true,
        ILogger<CodeComplexityTool>? logger = null)
    {
        _logger.LogInformation("🔍 analyze_complexity tool called for target: {TargetPath}", targetPath);

        try
        {
            var options = new ComplexityOptions
            {
                Threshold = threshold,
                IncludeCognitive = includeCognitive
            };

            var result = await _complexityService.AnalyzeComplexityAsync(targetPath, options);

            _logger.LogInformation("✅ Complexity analysis completed: {Success}, {MethodCount} methods analyzed",
                result.Success, result.Methods.Count);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Complexity analysis failed");
            return new ComplexityAnalysisResult
            {
                Success = false,
                TargetPath = targetPath,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }

    /// <summary>
    /// Calculates maintainability index for C# projects
    /// </summary>
    [McpServerTool, Description("Calculate maintainability index for C# projects")]
    public async Task<MaintainabilityAnalysisResult> measure_maintainability(
        [Description("Path to .csproj file or directory")] string targetPath,
        [Description("Minimum acceptable maintainability index (0-100)")] int minIndex = 60,
        ILogger<CodeComplexityTool>? logger = null)
    {
        _logger.LogInformation("📊 measure_maintainability tool called for target: {TargetPath}", targetPath);

        try
        {
            var options = new MaintainabilityOptions
            {
                MinIndex = minIndex,
                IncludeMetrics = true
            };

            var result = await _complexityService.CalculateMaintainabilityAsync(targetPath, options);

            _logger.LogInformation("✅ Maintainability analysis completed: {Success}, index: {Index}",
                result.Success, result.MaintainabilityIndex);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Maintainability analysis failed");
            return new MaintainabilityAnalysisResult
            {
                Success = false,
                TargetPath = targetPath,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }

    /// <summary>
    /// Identifies complexity hotspots requiring attention
    /// </summary>
    [McpServerTool, Description("Identify complexity hotspots requiring attention")]
    public async Task<HotspotAnalysisResult> identify_hotspots(
        [Description("Path to analyze")] string targetPath,
        [Description("Complexity threshold")] int complexityThreshold = 10,
        [Description("Maintainability threshold")] int maintainabilityThreshold = 60,
        [Description("Maximum results to return")] int maxResults = 20,
        ILogger<CodeComplexityTool>? logger = null)
    {
        _logger.LogInformation("🔥 identify_hotspots tool called for target: {TargetPath}", targetPath);

        try
        {
            var options = new HotspotOptions
            {
                ComplexityThreshold = complexityThreshold,
                MaintainabilityThreshold = maintainabilityThreshold,
                MaxResults = maxResults
            };

            var result = await _complexityService.IdentifyHotspotsAsync(targetPath, options);

            _logger.LogInformation("✅ Hotspot analysis completed: {Success}, {HotspotCount} hotspots found",
                result.Success, result.Hotspots.Count);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Hotspot analysis failed");
            return new HotspotAnalysisResult
            {
                Success = false,
                TargetPath = targetPath,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }
}