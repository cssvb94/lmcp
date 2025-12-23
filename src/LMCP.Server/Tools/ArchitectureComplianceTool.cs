using LMCP.Server.Services;
using LMCP.Core.Models.Roslynator;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace LMCP.Server.Tools;

/// <summary>
/// MCP tools for architecture compliance analysis
/// </summary>
[McpServerToolType]
public class ArchitectureComplianceTool
{
    private readonly IArchitectureComplianceService _architectureService;
    private readonly ILogger<ArchitectureComplianceTool> _logger;

    public ArchitectureComplianceTool(
        IArchitectureComplianceService architectureService,
        ILogger<ArchitectureComplianceTool> logger)
    {
        _architectureService = architectureService;
        _logger = logger;
    }

    /// <summary>
    /// Checks architecture compliance and identifies violations
    /// </summary>
    [McpServerTool, Description("Check architecture compliance and identify violations")]
    public async Task<ArchitectureComplianceResult> check_compliance(
        [Description("Options for architecture compliance checking")] ArchitectureComplianceOptions options,
        ILogger<ArchitectureComplianceTool>? logger = null)
    {
        _logger.LogInformation("🔍 check_compliance tool called with {Rules} rules", options.EnabledRules.Count);

        try
        {
            var result = await _architectureService.CheckComplianceAsync(options);
            _logger.LogInformation("✅ Architecture compliance check completed: {Success}, {ViolationCount} violations found",
                result.Success, result.Violations.Count);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Architecture compliance check failed");
            return new ArchitectureComplianceResult
            {
                Success = false,
                TargetPath = string.Join(", ", options.IncludePatterns),
                ExecutionTime = TimeSpan.Zero
            };
        }
    }

    /// <summary>
    /// Analyzes architecture patterns and dependencies
    /// </summary>
    [McpServerTool, Description("Analyze architecture patterns and dependencies")]
    public async Task<ArchitectureAnalysisResult> analyze_architecture(
        [Description("Options for architecture analysis")] ArchitectureAnalysisOptions options,
        ILogger<ArchitectureComplianceTool>? logger = null)
    {
        _logger.LogInformation("🔍 analyze_architecture tool called for {TargetPath}", options.TargetPath);

        try
        {
            var result = await _architectureService.AnalyzeArchitectureAsync(options);
            _logger.LogInformation("✅ Architecture analysis completed: {Success}, {ViolationCount} violations found",
                result.Success, result.Violations.Count);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Architecture analysis failed");
            return new ArchitectureAnalysisResult
            {
                Success = false,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }

    /// <summary>
    /// Generates an architecture compliance report
    /// </summary>
    [McpServerTool, Description("Generate an architecture compliance report")]
    public async Task<ArchitectureReportResult> generate_architecture_report(
        [Description("Options for architecture report generation")] ArchitectureReportOptions options,
        ILogger<ArchitectureComplianceTool>? logger = null)
    {
        _logger.LogInformation("📋 generate_architecture_report tool called for {Format} format", options.Format);

        try
        {
            var result = await _architectureService.GenerateArchitectureReportAsync(options);
            _logger.LogInformation("✅ Architecture report generation completed: {Success}, format: {Format}",
                result.Success, result.Format);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Architecture report generation failed");
            return new ArchitectureReportResult
            {
                Success = false,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }
}