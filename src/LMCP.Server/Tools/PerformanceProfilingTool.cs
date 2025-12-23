using LMCP.Server.Services;
using LMCP.Core.Models.Roslynator;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace LMCP.Server.Tools;

/// <summary>
/// MCP tools for performance profiling and analysis
/// </summary>
[McpServerToolType]
public class PerformanceProfilingTool
{
    private readonly IPerformanceProfilingService _performanceService;
    private readonly ILogger<PerformanceProfilingTool> _logger;

    public PerformanceProfilingTool(
        IPerformanceProfilingService performanceService,
        ILogger<PerformanceProfilingTool> logger)
    {
        _performanceService = performanceService;
        _logger = logger;
    }

    /// <summary>
    /// Profiles code for performance issues and bottlenecks
    /// </summary>
    [McpServerTool, Description("Profile code for performance issues and bottlenecks")]
    public async Task<PerformanceProfilingResult> profile_performance(
        [Description("Options for performance profiling including patterns and rules")] ProfilePerformanceOptions options,
        ILogger<PerformanceProfilingTool>? logger = null)
    {
        _logger.LogInformation("🔍 profile_performance tool called with {Rules} rules", options.EnabledRules.Count);

        try
        {
            var result = await _performanceService.ProfilePerformanceAsync(options);
            _logger.LogInformation("✅ Performance profiling completed: {Success}, {IssueCount} issues found",
                result.Success, result.Issues.Count);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Performance profiling failed");
            return new PerformanceProfilingResult
            {
                Success = false,
                TargetPath = string.Join(", ", options.IncludePatterns),
                ExecutionTime = TimeSpan.Zero
            };
        }
    }

    /// <summary>
    /// Analyzes patterns used for performance profiling
    /// </summary>
    [McpServerTool, Description("Analyze patterns used for performance profiling")]
    public async Task<PatternsAnalysisResult> analyze_patterns(
        [Description("Options for pattern analysis including custom patterns")] PerformanceAnalyzePatternsOptions options,
        ILogger<PerformanceProfilingTool>? logger = null)
    {
        _logger.LogInformation("🔍 analyze_patterns tool called");

        try
        {
            var result = await _performanceService.AnalyzePatternsAsync(options);
            _logger.LogInformation("✅ Pattern analysis completed: {Success}, {MatchCount} pattern matches found",
                result.Success, result.Matches.Count);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Pattern analysis failed");
            return new PatternsAnalysisResult
            {
                Success = false,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }

    /// <summary>
    /// Analyzes performance hotspots in the codebase
    /// </summary>
    [McpServerTool, Description("Analyze performance hotspots in the codebase")]
    public async Task<PerformanceHotspotAnalysisResult> analyze_hotspots(
        [Description("Options for hotspot analysis including target path and filters")] AnalyzeHotspotsOptions options,
        ILogger<PerformanceProfilingTool>? logger = null)
    {
        _logger.LogInformation("🔍 analyze_hotspots tool called for {TargetPath}", options.TargetPath);

        try
        {
            var result = await _performanceService.AnalyzeHotspotsAsync(options);
            _logger.LogInformation("✅ Hotspot analysis completed: {Success}, {HotspotCount} hotspots found",
                result.Success, result.Hotspots.Count);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Hotspot analysis failed");
            return new PerformanceHotspotAnalysisResult
            {
                Success = false,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }

    /// <summary>
    /// Generates a performance profiling report
    /// </summary>
    [McpServerTool, Description("Generate a performance profiling report")]
    public async Task<PerformanceReportResult> generate_report(
        [Description("Options for report generation including format and filters")] GeneratePerformanceReportOptions options,
        ILogger<PerformanceProfilingTool>? logger = null)
    {
        _logger.LogInformation("📋 generate_report tool called for {Format} format", options.Format);

        try
        {
            var result = await _performanceService.GenerateReportAsync(options);
            _logger.LogInformation("✅ Report generation completed: {Success}, format: {Format}",
                result.Success, result.Format);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Report generation failed");
            return new PerformanceReportResult
            {
                Success = false,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }
}