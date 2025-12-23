using LMCP.Server.Services;
using LMCP.Core.Models.Roslynator;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace LMCP.Server.Tools;

/// <summary>
/// MCP tools for OWASP security analysis
/// </summary>
[McpServerToolType]
public class OwaspSecurityTool
{
    private readonly IOwaspSecurityService _owaspService;
    private readonly ILogger<OwaspSecurityTool> _logger;

    public OwaspSecurityTool(
        IOwaspSecurityService owaspService,
        ILogger<OwaspSecurityTool> logger)
    {
        _owaspService = owaspService;
        _logger = logger;
    }

    /// <summary>
    /// Analyzes code for OWASP security vulnerabilities
    /// </summary>
    [McpServerTool, Description("Analyze code for OWASP security vulnerabilities")]
    public async Task<OwaspSecurityResult> analyze_security(
        [Description("Options for OWASP security analysis")] OwaspSecurityOptions options,
        ILogger<OwaspSecurityTool>? logger = null)
    {
        _logger.LogInformation("🔒 analyze_security tool called with {Rules} rules", options.EnabledVulnerabilities.Count);

        try
        {
            var result = await _owaspService.AnalyzeSecurityAsync(options);
            _logger.LogInformation("✅ OWASP security analysis completed: {Success}, {VulnerabilityCount} vulnerabilities found",
                result.Success, result.Vulnerabilities.Count);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ OWASP security analysis failed");
            return new OwaspSecurityResult
            {
                Success = false,
                TargetPath = string.Join(", ", options.IncludePatterns),
                ExecutionTime = TimeSpan.Zero
            };
        }
    }

    /// <summary>
    /// Performs deep OWASP security analysis with taint tracking
    /// </summary>
    [McpServerTool, Description("Perform deep OWASP security analysis with taint tracking")]
    public async Task<OwaspAnalysisResult> perform_deep_analysis(
        [Description("Options for deep OWASP analysis")] OwaspAnalysisOptions options,
        ILogger<OwaspSecurityTool>? logger = null)
    {
        _logger.LogInformation("🔬 perform_deep_analysis tool called for {TargetPath}", options.TargetPath);

        try
        {
            var result = await _owaspService.PerformDeepAnalysisAsync(options);
            _logger.LogInformation("✅ Deep OWASP analysis completed: {Success}, {VulnerabilityCount} vulnerabilities found",
                result.Success, result.Vulnerabilities.Count);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Deep OWASP analysis failed");
            return new OwaspAnalysisResult
            {
                Success = false,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }

    /// <summary>
    /// Generates an OWASP security report
    /// </summary>
    [McpServerTool, Description("Generate an OWASP security report")]
    public async Task<OwaspReportResult> generate_security_report(
        [Description("Options for OWASP security report generation")] OwaspReportOptions options,
        ILogger<OwaspSecurityTool>? logger = null)
    {
        _logger.LogInformation("📋 generate_security_report tool called for {Format} format", options.Format);

        try
        {
            var result = await _owaspService.GenerateSecurityReportAsync(options);
            _logger.LogInformation("✅ OWASP security report generation completed: {Success}, format: {Format}",
                result.Success, result.Format);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ OWASP security report generation failed");
            return new OwaspReportResult
            {
                Success = false,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }
}