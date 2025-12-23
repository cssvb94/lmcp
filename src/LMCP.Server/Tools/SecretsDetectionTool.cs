using LMCP.Server.Services;
using LMCP.Core.Models.Roslynator;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Text.Json;

namespace LMCP.Server.Tools;

/// <summary>
/// MCP tools for secrets detection and analysis
/// </summary>
[McpServerToolType]
public class SecretsDetectionTool
{
    private readonly ISecretsDetectionService _secretsService;
    private readonly ILogger<SecretsDetectionTool> _logger;

    public SecretsDetectionTool(
        ISecretsDetectionService secretsService,
        ILogger<SecretsDetectionTool> logger)
    {
        _secretsService = secretsService;
        _logger = logger;
    }

    /// <summary>
    /// Scans codebase for potential secrets and sensitive information
    /// </summary>
    [McpServerTool, Description("Scan codebase for potential secrets and sensitive information")]
    public async Task<SecretsScanResult> scan_secrets(
        [Description("Options for secrets scanning including patterns and file types")] ScanSecretsOptions options,
        ILogger<SecretsDetectionTool>? logger = null)
    {
        _logger.LogInformation("🔍 scan_secrets tool called with {IncludePatterns} patterns", options.IncludePatterns.Count);

        try
        {
            var result = await _secretsService.ScanSecretsAsync(options);
            _logger.LogInformation("✅ Secrets scan completed: {Success}, {FindingCount} findings in {FileCount} files",
                result.Success, result.Findings.Count, result.Summary.FilesWithFindings);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Secrets scan failed");
            return new SecretsScanResult
            {
                Success = false,
                TargetPath = string.Join(", ", options.IncludePatterns),
                ExecutionTime = TimeSpan.Zero
            };
        }
    }

    /// <summary>
    /// Analyzes patterns used for secrets detection
    /// </summary>
    [McpServerTool, Description("Analyze patterns used for secrets detection")]
    public async Task<PatternsAnalysisResult> analyze_patterns(
        [Description("Options for pattern analysis including custom patterns")] AnalyzePatternsOptions options,
        ILogger<SecretsDetectionTool>? logger = null)
    {
        _logger.LogInformation("🔍 analyze_patterns tool called");

        try
        {
            var result = await _secretsService.AnalyzePatternsAsync(options);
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
    /// Generates a report from secrets scan results
    /// </summary>
    [McpServerTool, Description("Generate a report from secrets scan results")]
    public async Task<SecretsReportResult> generate_report(
        [Description("Options for report generation including format and filters")] GenerateReportOptions options,
        ILogger<SecretsDetectionTool>? logger = null)
    {
        _logger.LogInformation("📋 generate_report tool called for {Format} format", options.Format);

        try
        {
            var result = await _secretsService.GenerateReportAsync(options);
            _logger.LogInformation("✅ Report generation completed: {Success}, format: {Format}",
                result.Success, result.Format);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Report generation failed");
            return new SecretsReportResult
            {
                Success = false,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }
}